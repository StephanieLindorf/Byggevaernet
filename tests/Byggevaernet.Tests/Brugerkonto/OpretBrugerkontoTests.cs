using Byggevaernet.Api.Data;
using Byggevaernet.Api.Identity;
using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;

namespace Byggevaernet.Tests.Brugerkonto;

public class OpretBrugerkontoTests
{
    [Fact]
    public async Task US_1_1_Kriterie1_OpretterKontoOgLoggerBrugerInd()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "bruger@example.com",
                Adgangskode = "Sikker1!",
                GentagAdgangskode = "Sikker1!"
            });

        var responseBody = await response.Content.ReadFromJsonAsync<OpretBrugerkontoResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(responseBody!.ErOprettet);
        Assert.Empty(responseBody.Fejlbeskeder);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.NotEmpty(cookies);
    }

    [Fact]
    public async Task US_1_3_Kriterie1_OpretterPraecisEtByggeprojekt()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "bygger@example.com",
                Adgangskode = "Sikker1!",
                GentagAdgangskode = "Sikker1!"
            });

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Single(await context.Users.ToListAsync());
        Assert.Single(await context.Byggeprojekter.ToListAsync());
    }

    [Fact]
    public async Task US_1_1_Kriterie2_AfviserEksisterendeEmail()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();
        var request = new OpretBrugerkontoRequest
        {
            Email = "eksisterende@example.com",
            Adgangskode = "Sikker1!",
            GentagAdgangskode = "Sikker1!"
        };

        await client.PostAsJsonAsync("/api/brugerkonto/opret", request);
        var response = await client.PostAsJsonAsync("/api/brugerkonto/opret", request);
        var responseBody = await response.Content.ReadFromJsonAsync<OpretBrugerkontoResponse>();

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single(responseBody!.Fejlbeskeder);
        Assert.Contains("allerede i brug", responseBody.Fejlbeskeder[0]);
        Assert.Single(await context.Users.ToListAsync());
    }

    [Fact]
    public async Task US_1_1_Kriterie4_AfviserUgyldigAdgangskode()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "adgangskode@example.com",
                Adgangskode = "kort",
                GentagAdgangskode = "kort"
            });

        var responseBody = await response.Content.ReadFromJsonAsync<OpretBrugerkontoResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(4, responseBody!.Fejlbeskeder.Count);
        Assert.Contains(responseBody.Fejlbeskeder, fejlbesked => fejlbesked.Contains("mindst 6 tegn"));
        Assert.Contains(responseBody.Fejlbeskeder, fejlbesked => fejlbesked.Contains("stort bogstav"));
        Assert.Contains(responseBody.Fejlbeskeder, fejlbesked => fejlbesked.Contains("tal"));
        Assert.Contains(responseBody.Fejlbeskeder, fejlbesked => fejlbesked.Contains("specialtegn"));
    }

    [Fact]
    public async Task US_1_1_Kriterie5_AfviserUensAdgangskoder()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "uens@example.com",
                Adgangskode = "Sikker1!",
                GentagAdgangskode = "Anden1!"
            });

        var responseBody = await response.Content.ReadFromJsonAsync<OpretBrugerkontoResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Adgangskoderne er ikke ens."], responseBody!.Fejlbeskeder);
    }

    [Fact]
    public void US_1_1_Kriterie4_ViserDanskeFejlbeskeder()
    {
        var describer = new DanskIdentityErrorDescriber();

        Assert.Equal("Forkert adgangskode.", describer.PasswordMismatch().Description);
        Assert.Contains("E-mailadressen", describer.DuplicateUserName("bruger@example.com").Description);
        Assert.Contains("E-mailadressen", describer.InvalidUserName("bruger@example.com").Description);
        Assert.Contains("specialtegn", describer.PasswordRequiresNonAlphanumeric().Description);
    }

    private sealed class BrugerkontoWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public BrugerkontoWebApplicationFactory()
        {
            connection.Open();
        }

        public async Task EnsureDatabaseCreatedAsync()
        {
            await using var scope = Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
            await context.Database.EnsureCreatedAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ByggevaernetDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ByggevaernetDbContext>>();

                services.AddDbContext<ByggevaernetDbContext>(options =>
                    options.UseSqlite(connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                connection.Dispose();
            }
        }
    }
}

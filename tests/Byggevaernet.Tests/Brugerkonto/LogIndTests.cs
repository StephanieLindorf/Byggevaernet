using Byggevaernet.Shared.Brugerkonto;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Byggevaernet.Tests.Brugerkonto;

public class LogIndTests
{
    [Fact]
    public async Task US_1_2_Kriterie1_LogIndOgHenterSessionensEmail()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var opretClient = factory.CreateClient();
        var email = "bruger@example.com";
        const string adgangskode = "Sikker1!";

        var opretResponse = await opretClient.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = email,
                Adgangskode = adgangskode,
                GentagAdgangskode = adgangskode
            });
        Assert.Equal(HttpStatusCode.Created, opretResponse.StatusCode);

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        var loginResponse = await client.PostAsJsonAsync(
            "/api/brugerkonto/login",
            new LogIndRequest
            {
                Email = email,
                Adgangskode = adgangskode
            });
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LogIndResponse>();

        var sessionResponse = await client.GetAsync("/api/brugerkonto/session");
        var session = await sessionResponse.Content.ReadFromJsonAsync<BrugerSessionResponse>();

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.True(loginBody!.ErLoggetInd);
        Assert.Empty(loginBody.Fejlbeskeder);
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        Assert.Equal(email, session!.Email);
    }

    [Fact]
    public async Task US_1_4_Kriterie2_AfviserSessionUdenLogin()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/brugerkonto/session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task US_1_2_Kriterie2_3_GiverSammeFejlUdenSession()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var opretClient = factory.CreateClient();
        const string adgangskode = "Sikker1!";

        var opretResponse = await opretClient.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = "bruger@example.com",
                Adgangskode = adgangskode,
                GentagAdgangskode = adgangskode
            });
        Assert.Equal(HttpStatusCode.Created, opretResponse.StatusCode);

        var forkertAdgangskode = await LogIndAsync(factory, "bruger@example.com", "Forkert1!");
        var ukendtEmail = await LogIndAsync(factory, "ukendt@example.com", adgangskode);

        Assert.Equal(HttpStatusCode.BadRequest, forkertAdgangskode.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ukendtEmail.StatusCode);
        Assert.Equal(forkertAdgangskode.Body!.Fejlbeskeder, ukendtEmail.Body!.Fejlbeskeder);
        Assert.Equal(["E-mail eller adgangskode er forkert."], forkertAdgangskode.Body.Fejlbeskeder);
        Assert.False(forkertAdgangskode.Body.ErLoggetInd);
        Assert.False(ukendtEmail.Body.ErLoggetInd);
        Assert.Null(forkertAdgangskode.SetCookie);
        Assert.Null(ukendtEmail.SetCookie);
    }

    private static async Task<(HttpStatusCode StatusCode, LogIndResponse? Body, string? SetCookie)> LogIndAsync(
        BrugerkontoWebApplicationFactory factory,
        string email,
        string adgangskode)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/login",
            new LogIndRequest
            {
                Email = email,
                Adgangskode = adgangskode
            });

        var body = await response.Content.ReadFromJsonAsync<LogIndResponse>();
        var setCookie = response.Headers.TryGetValues("Set-Cookie", out var values)
            ? string.Join("; ", values)
            : null;

        return (response.StatusCode, body, setCookie);
    }
}

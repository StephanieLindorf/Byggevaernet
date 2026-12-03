using Byggevaernet.Api.Data;
using Byggevaernet.Tests.Analyser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Byggevaernet.Api.Analyser.Sprogmodel;

namespace Byggevaernet.Tests.Brugerkonto;

internal sealed class BrugerkontoWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string connectionString =
        $"Data Source=Byggevaernet-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection connection;
    private readonly SaveChangesInterceptor? saveChangesInterceptor;
    private readonly Action<ByggevaernetDbContext>? initialiserDatabase;
    private readonly TimeProvider? tidsudbyder;

    public BrugerkontoWebApplicationFactory(
        SaveChangesInterceptor? saveChangesInterceptor = null,
        Action<ByggevaernetDbContext>? initialiserDatabase = null,
        FakeDokumentAnalysator? analysator = null,
        TimeProvider? tidsudbyder = null)
    {
        this.saveChangesInterceptor = saveChangesInterceptor;
        this.initialiserDatabase = initialiserDatabase;
        this.tidsudbyder = tidsudbyder;
        Analysator = analysator ?? new FakeDokumentAnalysator();
        connection = new SqliteConnection(connectionString);
        connection.Open();

        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;
        using var context = new ByggevaernetDbContext(options);
        context.Database.EnsureCreated();
        this.initialiserDatabase?.Invoke(context);
        context.SaveChanges();
        Analysator.AngivDokumenttekstopslag(options);
    }

    public FakeDokumentAnalysator Analysator { get; }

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
            {
                options.UseSqlite(connectionString);
                if (saveChangesInterceptor is not null)
                {
                    options.AddInterceptors(saveChangesInterceptor);
                }
            });

            services.RemoveAll<IDokumentAnalysator>();
            services.AddSingleton<IDokumentAnalysator>(Analysator);

            if (tidsudbyder is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(tidsudbyder);
            }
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

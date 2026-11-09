using Byggevaernet.Api.Data;
using Byggevaernet.Api.Services;
using Byggevaernet.Tests.Analyser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Byggevaernet.Tests.Brugerkonto;

internal sealed class BrugerkontoWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly SaveChangesInterceptor? saveChangesInterceptor;
    private readonly Action<ByggevaernetDbContext>? initialiserDatabase;

    public BrugerkontoWebApplicationFactory(
        SaveChangesInterceptor? saveChangesInterceptor = null,
        Action<ByggevaernetDbContext>? initialiserDatabase = null,
        FakeDokumentAnalysator? analysator = null)
    {
        this.saveChangesInterceptor = saveChangesInterceptor;
        this.initialiserDatabase = initialiserDatabase;
        Analysator = analysator ?? new FakeDokumentAnalysator();
        connection.Open();

        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connection)
            .Options;
        using var context = new ByggevaernetDbContext(options);
        context.Database.EnsureCreated();
        this.initialiserDatabase?.Invoke(context);
        context.SaveChanges();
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
                options.UseSqlite(connection);
                if (saveChangesInterceptor is not null)
                {
                    options.AddInterceptors(saveChangesInterceptor);
                }
            });

            services.AddSingleton<IDokumentAnalysator>(Analysator);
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

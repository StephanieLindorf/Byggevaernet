using Byggevaernet.Api.Data;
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

    public BrugerkontoWebApplicationFactory(SaveChangesInterceptor? saveChangesInterceptor = null)
    {
        this.saveChangesInterceptor = saveChangesInterceptor;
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
            {
                options.UseSqlite(connection);
                if (saveChangesInterceptor is not null)
                {
                    options.AddInterceptors(saveChangesInterceptor);
                }
            });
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

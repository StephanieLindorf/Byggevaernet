using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Brugerkonto;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Tests.Brugerkonto;

public class BrugerkontoRollbackTests
{
    [Fact]
    public async Task OpretAsync_RullerBrugerOgProjektTilbageHvisLagringAfProjektFejler()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            new AfvisNytByggeprojektInterceptor());
        await factory.EnsureDatabaseCreatedAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<BrugerkontoService>();

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.OpretAsync(
                    new OpretBrugerkontoRequest
                    {
                        Email = "rollback@example.com",
                        Adgangskode = "Sikker1!",
                        GentagAdgangskode = "Sikker1!"
                    },
                    CancellationToken.None));

            Assert.Equal("Simuleret fejl ved lagring af byggeprojekt.", exception.Message);
        }

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var context = verifyScope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        Assert.Empty(await context.Users.ToListAsync());
        Assert.Empty(await context.Byggeprojekter.ToListAsync());
    }

    private sealed class AfvisNytByggeprojektInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context?.ChangeTracker.Entries<Byggeprojekt>()
                    .Any(entry => entry.State == EntityState.Added) == true)
            {
                throw new InvalidOperationException("Simuleret fejl ved lagring af byggeprojekt.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}

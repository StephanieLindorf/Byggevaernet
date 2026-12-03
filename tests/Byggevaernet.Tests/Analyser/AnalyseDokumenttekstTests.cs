using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Brugerkonto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public class AnalyseDokumenttekstTests
{
    [Fact]
    public async Task ADR_0001_BaggrundstjenesteSenderKompletDokumentEnGang()
    {
        var analyseId = Guid.NewGuid();
        var analysator = new FakeDokumentAnalysator();
        await using var factory = new BrugerkontoWebApplicationFactory(
            initialiserDatabase: context => context.Add(OpretDokument(analyseId)),
            analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(analyseId, timeout.Token);

        Assert.Equal(1, analysator.AntalKald);
        Assert.Equal(
            "[SIDE 1]\nFørste side\n[SIDE 2]\nAnden side",
            Assert.Single(analysator.Dokumenttekster));

        await VentPaaFaerdigAsync(factory, analyseId, timeout.Token);
    }

    private static Dokument OpretDokument(Guid analyseId)
    {
        var bruger = new Bruger { Id = Guid.NewGuid().ToString() };
        var dokument = new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = "kontrakt.pdf",
            Byggeprojekt = new Byggeprojekt
            {
                Id = Guid.NewGuid(),
                Bruger = bruger
            },
            DokumentFil = new DokumentFil { Indhold = [1] },
            Sider =
            [
                new Side { Sidenummer = 2, Tekst = "Anden side" },
                new Side { Sidenummer = 1, Tekst = "Første side" }
            ]
        };
        dokument.Analyse = new Analyse
        {
            Id = analyseId,
            Status = AnalyseStatus.Afventer
        };

        return dokument;
    }

    private static async Task VentPaaFaerdigAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();

        while (await context.Analyser
            .Where(analyse => analyse.Id == analyseId)
            .Select(analyse => analyse.Status)
            .SingleAsync(cancellationToken) != AnalyseStatus.Faerdig)
        {
            await Task.Delay(20, cancellationToken);
        }
    }
}

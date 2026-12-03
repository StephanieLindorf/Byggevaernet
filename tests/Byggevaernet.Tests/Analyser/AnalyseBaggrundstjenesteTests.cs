using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Brugerkonto;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Byggevaernet.Api.Analyser.Koe;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public class AnalyseBaggrundstjenesteTests
{
    [Fact]
    public async Task US_2_5_Kriterie4_GenstartMarkererIGangSomFejletMedAfbrudsbesked()
    {
        var afbrudt = Guid.NewGuid();
        await using var factory = new BrugerkontoWebApplicationFactory(
            initialiserDatabase: context => context.Add(
                OpretDokument(afbrudt, AnalyseStatus.IGang, DateTimeOffset.UtcNow)));

        await factory.EnsureDatabaseCreatedAsync();

        Assert.Equal(AnalyseStatus.Fejlet, await HentStatusAsync(factory, afbrudt));
        Assert.Equal(
            "Analysen blev afbrudt. Start den igen.",
            await HentFejlbeskedAsync(factory, afbrudt));
    }

    [Fact]
    public async Task US_2_5_Kriterie6_GenindlaeserAfventendeAnalyserIOprettelsesraekkefoelge()
    {
        var oprettet = DateTimeOffset.UtcNow;
        var foerste = Guid.NewGuid();
        var anden = Guid.NewGuid();
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        await using var factory = new BrugerkontoWebApplicationFactory(
            initialiserDatabase: context => context.AddRange(
                OpretDokument(foerste, AnalyseStatus.Afventer, oprettet),
                OpretDokument(anden, AnalyseStatus.Afventer, oprettet.AddSeconds(1))),
            analysator: analysator);

        await factory.EnsureDatabaseCreatedAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(foerste, timeout.Token);

        Assert.Equal(AnalyseStatus.IGang, await HentStatusAsync(factory, foerste));
        Assert.Equal(AnalyseStatus.Afventer, await HentStatusAsync(factory, anden));

        analysator.Frigiv();
        await analysator.VentPaaStartAsync(anden, timeout.Token);
        await VentPaaStatusAsync(
            factory,
            anden,
            status => status == AnalyseStatus.Faerdig);

        Assert.Equal(new[] { foerste, anden }, analysator.StartedeAnalyser);
    }

    [Fact]
    public async Task US_2_5_Kriterie5_AfventerAnalyseMensFoersteAnalyseKoerer()
    {
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();

        var foerste = Guid.NewGuid();
        var anden = Guid.NewGuid();
        await GemAnalyserAsync(factory, foerste, anden);
        HentKoe(factory).LaegIKoe(foerste);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(foerste, timeout.Token);
        HentKoe(factory).LaegIKoe(anden);

        Assert.Equal(AnalyseStatus.IGang, await HentStatusAsync(factory, foerste));
        Assert.Equal(AnalyseStatus.Afventer, await HentStatusAsync(factory, anden));
        Assert.Equal(new[] { foerste }, analysator.StartedeAnalyser);

        analysator.Frigiv();
        await analysator.VentPaaStartAsync(anden, timeout.Token);
        await VentPaaStatusAsync(
            factory,
            foerste,
            status => status == AnalyseStatus.Faerdig);
        await VentPaaStatusAsync(
            factory,
            anden,
            status => status == AnalyseStatus.Faerdig);

        Assert.Equal(new[] { foerste, anden }, analysator.StartedeAnalyser);
    }

    [Fact]
    public async Task US_2_5_Kriterie3_FejlViserFastBeskedOgStopperIkkeKoen()
    {
        var analysator = new FakeDokumentAnalysator();
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();

        var fejletAnalyse = Guid.NewGuid();
        var naesteAnalyse = Guid.NewGuid();
        await GemAnalyserAsync(factory, fejletAnalyse, naesteAnalyse);
        analysator.FejlFor(fejletAnalyse);
        HentKoe(factory).LaegIKoe(fejletAnalyse);
        HentKoe(factory).LaegIKoe(naesteAnalyse);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(naesteAnalyse, timeout.Token);
        await VentPaaStatusAsync(
            factory,
            naesteAnalyse,
            status => status == AnalyseStatus.Faerdig);

        Assert.Equal(AnalyseStatus.Fejlet, await HentStatusAsync(factory, fejletAnalyse));
        Assert.Equal(
            "Analysen kunne ikke gennemføres. Start den igen.",
            await HentFejlbeskedAsync(factory, fejletAnalyse));
        Assert.Equal(new[] { fejletAnalyse, naesteAnalyse }, analysator.StartedeAnalyser);
    }

    [Fact]
    public async Task AnalyseBaggrundstjeneste_SpringerSlettetAnalyseOver()
    {
        var analysator = new FakeDokumentAnalysator();
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();

        var slettetAnalyse = Guid.NewGuid();
        var bestaerendeAnalyse = Guid.NewGuid();
        await GemAnalyserAsync(factory, slettetAnalyse, bestaerendeAnalyse);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
            var slettet = await context.Analyser.SingleAsync(analyse => analyse.Id == slettetAnalyse);
            context.Analyser.Remove(slettet);
            await context.SaveChangesAsync();
        }

        HentKoe(factory).LaegIKoe(slettetAnalyse);
        HentKoe(factory).LaegIKoe(bestaerendeAnalyse);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(bestaerendeAnalyse, timeout.Token);
        await VentPaaStatusAsync(
            factory,
            bestaerendeAnalyse,
            status => status == AnalyseStatus.Faerdig);

        Assert.Equal(new[] { bestaerendeAnalyse }, analysator.StartedeAnalyser);
    }

    [Fact]
    public async Task US_2_5_Kriterie4_ApiStopBevarerIGangStatus()
    {
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        var connectionString = $"Data Source=api-stop-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var aabentAnker = new SqliteConnection(connectionString);
        await aabentAnker.OpenAsync();
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;
        await using (var context = new ByggevaernetDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();
        }
        analysator.AngivDokumenttekstopslag(options);

        var koe = new AnalyseKoe();
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddDbContext<ByggevaernetDbContext>(dbOptions => dbOptions.UseSqlite(connectionString))
            .AddSingleton<IDokumentAnalysator>(analysator)
            .BuildServiceProvider();
        var tjeneste = new AnalyseBaggrundstjeneste(
            provider.GetRequiredService<IServiceScopeFactory>(),
            koe,
            provider.GetRequiredService<ILogger<AnalyseBaggrundstjeneste>>());
        await tjeneste.StartAsync(CancellationToken.None);
        var analyseId = Guid.NewGuid();
        await using (var context = new ByggevaernetDbContext(options))
        {
            context.Add(OpretDokument(
                analyseId,
                AnalyseStatus.Afventer,
                DateTimeOffset.UtcNow));
            await context.SaveChangesAsync();
        }

        koe.LaegIKoe(analyseId);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(analyseId, timeout.Token);
        await tjeneste.StopAsync(timeout.Token);

        await using var verifyContext = new ByggevaernetDbContext(options);
        var analyse = await verifyContext.Analyser.SingleAsync(item => item.Id == analyseId);
        Assert.Equal(AnalyseStatus.IGang, analyse.Status);
        Assert.Null(analyse.Fejlbesked);
    }

    [Fact]
    public async Task Testing_RegistrererFakeOgIkkeSimuleretAnalysator()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();

        var analysatorer = factory.Services.GetServices<IDokumentAnalysator>().ToArray();

        Assert.Single(analysatorer);
        Assert.IsType<FakeDokumentAnalysator>(analysatorer[0]);
    }

    private static async Task GemAnalyserAsync(
        BrugerkontoWebApplicationFactory factory,
        params Guid[] analyseIder)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        context.AddRange(analyseIder.Select((id, index) =>
            OpretDokument(id, AnalyseStatus.Afventer, DateTimeOffset.UtcNow.AddSeconds(index))));
        await context.SaveChangesAsync();
    }

    private static Dokument OpretDokument(
        Guid analyseId,
        AnalyseStatus status,
        DateTimeOffset oprettet)
    {
        var bruger = new Bruger { Id = Guid.NewGuid().ToString() };
        var byggeprojekt = new Byggeprojekt
        {
            Id = Guid.NewGuid(),
            Oprettet = oprettet,
            Bruger = bruger
        };
        var dokument = new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = $"{analyseId}.pdf",
            Byggeprojekt = byggeprojekt,
            DokumentFil = new DokumentFil { Indhold = [1, 2, 3] },
            Sider =
            [
                new Side { Sidenummer = 1, Tekst = $"Dokument {analyseId}" }
            ]
        };
        dokument.Analyse = new Analyse
        {
            Id = analyseId,
            Oprettet = oprettet,
            Status = status
        };

        return dokument;
    }

    private static AnalyseKoe HentKoe(BrugerkontoWebApplicationFactory factory) =>
        factory.Services.GetRequiredService<AnalyseKoe>();

    private static async Task<AnalyseStatus> HentStatusAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        return await context.Analyser
            .Where(analyse => analyse.Id == analyseId)
            .Select(analyse => analyse.Status)
            .SingleAsync();
    }

    private static async Task<string?> HentFejlbeskedAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        return await context.Analyser
            .Where(analyse => analyse.Id == analyseId)
            .Select(analyse => analyse.Fejlbesked)
            .SingleAsync();
    }

    private static async Task VentPaaStatusAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId,
        Func<AnalyseStatus, bool> opfyldt)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(20));

        try
        {
            do
            {
                if (opfyldt(await HentStatusAsync(factory, analyseId)))
                {
                    return;
                }
            }
            while (await timer.WaitForNextTickAsync(timeout.Token));
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw new TimeoutException($"Analyse {analyseId} nåede ikke den forventede status.");
        }
    }
}

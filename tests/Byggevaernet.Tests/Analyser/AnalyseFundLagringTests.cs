using System.Collections.Concurrent;
using System.Net;
using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Brugerkonto;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Byggevaernet.Api.Analyser.Koe;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public sealed class AnalyseFundLagringTests
{
    [Fact]
    public async Task US_2_5_Kriterie2_GennemfoertAnalyseGemmerAlleFundOgFaerdig()
    {
        var analyseId = Guid.NewGuid();
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        await GemAnalyseAsync(factory, analyseId);

        factory.Analysator.AngivResultatFor(
            analyseId,
            new DokumentAnalyseResultat(
                [
                    new(
                        "Verificeret frist",
                        "verificeret citat",
                        1,
                        Fristtype.Absolut,
                        null,
                        null,
                        null),
                    new(
                        "Ikke verificeret frist",
                        "citat findes ikke",
                        1,
                        Fristtype.Relativ,
                        "en hændelse",
                        3,
                        Enhed.Dage)
                ],
                [
                    new(
                        "Mangler side",
                        "mangler side citat",
                        99,
                        "Forklaring")
                ]));
        factory.Services.GetRequiredService<AnalyseKoe>().LaegIKoe(analyseId);

        await VentPaaStatusAsync(factory, analyseId, AnalyseStatus.Faerdig);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var analyse = await context.Analyser
            .Include(item => item.Fund)
            .SingleAsync(item => item.Id == analyseId);
        var verificeretFrist = analyse.Fund.OfType<Frist>()
            .Single(item => item.Citat == "verificeret citat");
        var ikkeVerificeretFrist = analyse.Fund.OfType<Frist>()
            .Single(item => item.Citat == "citat findes ikke");
        var oekonomi = analyse.Fund.OfType<OekonomiskForhold>()
            .Single(item => item.Citat == "mangler side citat");
        var sideId = await context.Sider
            .Where(item => item.Sidenummer == 1)
            .Select(item => (Guid?)item.Id)
            .SingleAsync();

        Assert.Equal(AnalyseStatus.Faerdig, analyse.Status);
        Assert.Equal(3, analyse.Fund.Count);
        Assert.Equal("Verificeret frist", verificeretFrist.Beskrivelse);
        Assert.Equal("verificeret citat", verificeretFrist.Citat);
        Assert.Equal(1, verificeretFrist.Sidenummer);
        Assert.True(verificeretFrist.Verificeret);
        Assert.Equal(sideId, verificeretFrist.SideId);
        Assert.Equal(Fristtype.Absolut, verificeretFrist.Fristtype);
        Assert.Null(verificeretFrist.Haendelse);
        Assert.Null(verificeretFrist.Antal);
        Assert.Null(verificeretFrist.Enhed);
        Assert.Equal("Ikke verificeret frist", ikkeVerificeretFrist.Beskrivelse);
        Assert.Equal("citat findes ikke", ikkeVerificeretFrist.Citat);
        Assert.Equal(1, ikkeVerificeretFrist.Sidenummer);
        Assert.False(ikkeVerificeretFrist.Verificeret);
        Assert.Equal(sideId, ikkeVerificeretFrist.SideId);
        Assert.Equal(Fristtype.Relativ, ikkeVerificeretFrist.Fristtype);
        Assert.Equal("en hændelse", ikkeVerificeretFrist.Haendelse);
        Assert.Equal(3, ikkeVerificeretFrist.Antal);
        Assert.Equal(Enhed.Dage, ikkeVerificeretFrist.Enhed);
        Assert.Equal("Mangler side", oekonomi.Beskrivelse);
        Assert.Equal("mangler side citat", oekonomi.Citat);
        Assert.Equal(99, oekonomi.Sidenummer);
        Assert.False(oekonomi.Verificeret);
        Assert.Null(oekonomi.SideId);
        Assert.Equal("Forklaring", oekonomi.Forklaring);
    }

    [Fact]
    public async Task US_2_5_Kriterie3_FejlVedGemningRullerFundTilbageOgGemmerFastFejl()
    {
        var analyseId = Guid.NewGuid();
        await using var factory = new BrugerkontoWebApplicationFactory(
            saveChangesInterceptor: new AfvisGemningMedFundInterceptor());
        await factory.EnsureDatabaseCreatedAsync();
        await GemAnalyseAsync(factory, analyseId);

        factory.Analysator.AngivResultatFor(
            analyseId,
            new DokumentAnalyseResultat(
                [
                    new(
                        "Frist",
                        "Dokumenttekst",
                        1,
                        Fristtype.Absolut,
                        null,
                        null,
                        null)
                ],
                []));
        factory.Services.GetRequiredService<AnalyseKoe>().LaegIKoe(analyseId);

        await VentPaaStatusAsync(factory, analyseId, AnalyseStatus.Fejlet);

        Assert.Contains(analyseId, factory.Analysator.StartedeAnalyser);
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var analyse = await context.Analyser
            .Include(item => item.Fund)
            .SingleAsync(item => item.Id == analyseId);

        Assert.Equal(AnalyseStatus.Fejlet, analyse.Status);
        Assert.Equal("Analysen kunne ikke gennemføres. Start den igen.", analyse.Fejlbesked);
        Assert.Empty(analyse.Fund);
    }

    [Theory]
    [MemberData(nameof(ModelfejlData))]
    public async Task US_2_5_Kriterie3_ModelfejlGiverFejletUdenFund(Exception fejl)
    {
        var analyseId = Guid.NewGuid();
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        await GemAnalyseAsync(factory, analyseId);
        factory.Analysator.FejlFor(analyseId, fejl);
        factory.Services.GetRequiredService<AnalyseKoe>().LaegIKoe(analyseId);

        await VentPaaStatusAsync(factory, analyseId, AnalyseStatus.Fejlet);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var analyse = await context.Analyser
            .Include(item => item.Fund)
            .SingleAsync(item => item.Id == analyseId);

        Assert.Equal(AnalyseStatus.Fejlet, analyse.Status);
        Assert.Equal("Analysen kunne ikke gennemføres. Start den igen.", analyse.Fejlbesked);
        Assert.Empty(analyse.Fund);
    }

    [Fact]
    public async Task US_2_5_Kriterie3_KontekstOverskredetGiverSpecifikBeskedUdenOllamaKald()
    {
        var connectionString = $"Data Source=context-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var anchor = new SqliteConnection(connectionString);
        await anchor.OpenAsync();
        var analyseId = Guid.NewGuid();
        await OpretDatabaseAsync(connectionString, OpretDokument(analyseId));

        var handler = new TaellendeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var analysator = new OllamaDokumentAnalysator(
            httpClient,
            OpretKonfiguration(kontekstvindue: 1));
        using var provider = OpretProvider(connectionString, analysator);
        var koe = provider.GetRequiredService<AnalyseKoe>();
        var tjeneste = OpretTjeneste(provider, koe);

        await tjeneste.StartAsync(CancellationToken.None);
        koe.LaegIKoe(analyseId);
        await VentPaaStatusAsync(connectionString, analyseId, AnalyseStatus.Fejlet);

        Assert.Equal(0, handler.AntalKald);
        Assert.Equal(
            "Dokumentet indeholder for meget tekst til at kunne analyseres.",
            await HentFejlbeskedAsync(connectionString, analyseId));
        await tjeneste.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task US_2_5_Kriterie3_LogningIndeholderKunAnalyseIdOgFejltypenavn()
    {
        var connectionString = $"Data Source=logging-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var anchor = new SqliteConnection(connectionString);
        await anchor.OpenAsync();
        var analyseId = Guid.NewGuid();
        await OpretDatabaseAsync(connectionString, OpretDokument(analyseId));

        var analysator = new FakeDokumentAnalysator();
        var raaSvar = "GENKENDELIGT_RAA_SVAR";
        var fejl = new UgyldigtDokumentAnalyseSvarException(raaSvar);
        var options = OpretOptions(connectionString);
        analysator.AngivDokumenttekstopslag(options);
        analysator.FejlFor(analyseId, fejl);
        var loggerProvider = new TestLoggerProvider();
        using var provider = OpretProvider(connectionString, analysator, loggerProvider);
        var koe = provider.GetRequiredService<AnalyseKoe>();
        var tjeneste = OpretTjeneste(provider, koe);

        await tjeneste.StartAsync(CancellationToken.None);
        koe.LaegIKoe(analyseId);
        await VentPaaStatusAsync(connectionString, analyseId, AnalyseStatus.Fejlet);

        var poster = loggerProvider.Poster.ToArray();
        Assert.Contains(poster, item =>
            item.Besked.Contains(analyseId.ToString(), StringComparison.Ordinal)
            && item.Besked.Contains(nameof(UgyldigtDokumentAnalyseSvarException), StringComparison.Ordinal));
        Assert.All(poster, item => Assert.Null(item.Exception));
        Assert.DoesNotContain(poster, item => item.Besked.Contains(raaSvar, StringComparison.Ordinal));
        Assert.DoesNotContain(poster, item => item.Besked.Contains(fejl.Message, StringComparison.Ordinal));
        await tjeneste.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task US_2_5_Kriterie4_NedlukningEfterAnnulleringReturnererAnalyseOgEfterladerIGangUdenFund()
    {
        var connectionString = $"Data Source=shutdown-result-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var anchor = new SqliteConnection(connectionString);
        await anchor.OpenAsync();
        var analyseId = Guid.NewGuid();
        await OpretDatabaseAsync(connectionString, OpretDokument(analyseId));

        var analysator = new FakeDokumentAnalysator();
        var options = OpretOptions(connectionString);
        analysator.AngivDokumenttekstopslag(options);
        analysator.AngivResultatFor(
            analyseId,
            new DokumentAnalyseResultat(
                [
                    new(
                        "Frist",
                        "Dokumenttekst",
                        1,
                        Fristtype.Absolut,
                        null,
                        null,
                        null)
                ],
                []));
        analysator.ReturnerVedAnnulleringFor(analyseId);
        using var provider = OpretProvider(connectionString, analysator);
        var koe = provider.GetRequiredService<AnalyseKoe>();
        var tjeneste = OpretTjeneste(provider, koe);
        await tjeneste.StartAsync(CancellationToken.None);
        koe.LaegIKoe(analyseId);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(analyseId, timeout.Token);
        await VentPaaStatusAsync(connectionString, analyseId, AnalyseStatus.IGang);
        var stopTask = tjeneste.StopAsync(CancellationToken.None);
        await analysator.SvarReturneretFor(analyseId).WaitAsync(timeout.Token);
        await stopTask;

        await using var context = new ByggevaernetDbContext(options);
        var analyse = await context.Analyser
            .Include(item => item.Fund)
            .SingleAsync(item => item.Id == analyseId);
        Assert.Equal(AnalyseStatus.IGang, analyse.Status);
        Assert.Empty(analyse.Fund);
    }

    public static IEnumerable<object[]> ModelfejlData =>
    [
        [new DokumentAnalyseTimeoutException()],
        [new DokumentAnalyseForbindelsesException()],
        [new UgyldigtDokumentAnalyseSvarException("ugyldigt svar")]
    ];

    private static async Task GemAnalyseAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        context.Add(OpretDokument(analyseId));
        await context.SaveChangesAsync();
    }

    private static Dokument OpretDokument(Guid analyseId) =>
        new()
        {
            Id = Guid.NewGuid(),
            Navn = "analyse.pdf",
            Byggeprojekt = new Byggeprojekt
            {
                Id = Guid.NewGuid(),
                Bruger = new Bruger { Id = Guid.NewGuid().ToString() }
            },
            DokumentFil = new DokumentFil { Indhold = [1] },
            Sider = [new Side { Sidenummer = 1, Tekst = "Dokumenttekst verificeret citat" }],
            Analyse = new Analyse
            {
                Id = analyseId,
                Oprettet = DateTimeOffset.UtcNow,
                Status = AnalyseStatus.Afventer
            }
        };

    private static async Task OpretDatabaseAsync(
        string connectionString,
        Dokument dokument)
    {
        await using var context = new ByggevaernetDbContext(OpretOptions(connectionString));
        await context.Database.EnsureCreatedAsync();
        context.Add(dokument);
        await context.SaveChangesAsync();
    }

    private static DbContextOptions<ByggevaernetDbContext> OpretOptions(string connectionString) =>
        new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;

    private static ServiceProvider OpretProvider(
        string connectionString,
        IDokumentAnalysator analysator,
        ILoggerProvider? loggerProvider = null)
    {
        var services = new ServiceCollection()
            .AddLogging(builder =>
            {
                if (loggerProvider is not null)
                {
                    builder.AddProvider(loggerProvider);
                }
            })
            .AddDbContext<ByggevaernetDbContext>(options => options.UseSqlite(connectionString))
            .AddSingleton<AnalyseKoe>()
            .AddSingleton<IDokumentAnalysator>(analysator);
        return services.BuildServiceProvider();
    }

    private static AnalyseBaggrundstjeneste OpretTjeneste(
        ServiceProvider provider,
        AnalyseKoe koe) =>
        new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            koe,
            provider.GetRequiredService<ILogger<AnalyseBaggrundstjeneste>>());

    private static IConfiguration OpretKonfiguration(int kontekstvindue) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ollama:Adresse"] = "http://localhost:11434",
            ["Ollama:Model"] = "qwen3.5:4b",
            ["Ollama:Kontekstvindue"] = kontekstvindue.ToString(),
            ["Ollama:Temperatur"] = "0",
            ["Ollama:Think"] = "false",
            ["Ollama:TimeoutSekunder"] = "900"
        }).Build();

    private static async Task VentPaaStatusAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId,
        AnalyseStatus forventet)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await HentStatusAsync(factory, analyseId) != forventet)
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private static async Task VentPaaStatusAsync(
        string connectionString,
        Guid analyseId,
        AnalyseStatus forventet)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await HentStatusAsync(connectionString, analyseId) != forventet)
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private static async Task<AnalyseStatus> HentStatusAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid analyseId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        return await context.Analyser
            .Where(item => item.Id == analyseId)
            .Select(item => item.Status)
            .SingleAsync();
    }

    private static async Task<AnalyseStatus> HentStatusAsync(
        string connectionString,
        Guid analyseId)
    {
        await using var context = new ByggevaernetDbContext(OpretOptions(connectionString));
        return await context.Analyser
            .Where(item => item.Id == analyseId)
            .Select(item => item.Status)
            .SingleAsync();
    }

    private static async Task<string?> HentFejlbeskedAsync(
        string connectionString,
        Guid analyseId)
    {
        await using var context = new ByggevaernetDbContext(OpretOptions(connectionString));
        return await context.Analyser
            .Where(item => item.Id == analyseId)
            .Select(item => item.Fejlbesked)
            .SingleAsync();
    }

    private sealed class AfvisGemningMedFundInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context?.ChangeTracker.Entries<Fund>()
                .Any(entry => entry.State == EntityState.Added) == true)
            {
                throw new InvalidOperationException("Gemning af fund afvist.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class TaellendeHttpMessageHandler : HttpMessageHandler
    {
        public int AntalKald { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            AntalKald++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class TestLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<TestLog> Poster { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            new TestLogger(categoryName, Poster);

        public void Dispose()
        {
        }
    }

    private sealed record TestLog(
        string? Kategori,
        string Besked,
        Exception? Exception);

    private sealed class TestLogger(
        string categoryName,
        ConcurrentQueue<TestLog> poster) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull =>
            null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            poster.Enqueue(new TestLog(categoryName, formatter(state, exception), exception));
    }
}

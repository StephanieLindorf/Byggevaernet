using System.Net;
using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Byggevaernet.Api.Analyser.Koe;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public sealed class OllamaAnalyseLivscyklusTests
{
    [Fact]
    public async Task US_2_5_Kriterie3_TimeoutGiverFejletMedFastBesked()
    {
        var connectionString = $"Data Source=timeout-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var aabentAnker = new SqliteConnection(connectionString);
        await aabentAnker.OpenAsync();
        var analyseId = Guid.NewGuid();
        await OpretDatabaseAsync(connectionString, OpretDokument(analyseId));

        var handler = new VentendeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var analysator = new OllamaDokumentAnalysator(httpClient, OpretKonfiguration(1));
        using var provider = OpretProvider(connectionString, analysator);
        var koe = provider.GetRequiredService<AnalyseKoe>();
        var tjeneste = OpretTjeneste(provider, koe);

        await tjeneste.StartAsync(CancellationToken.None);
        koe.LaegIKoe(analyseId);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await VentPaaStatusAsync(connectionString, analyseId, AnalyseStatus.Fejlet, timeout.Token);

        Assert.Equal(TimeSpan.FromSeconds(1), httpClient.Timeout);
        Assert.Equal(1, handler.AntalKald);
        Assert.Equal(
            "Analysen kunne ikke gennemføres. Start den igen.",
            await HentFejlbeskedAsync(connectionString, analyseId));
        await tjeneste.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task US_2_5_Kriterie4_NedlukningMedOllamaAnalysatorEfterladerIGang()
    {
        var connectionString = $"Data Source=shutdown-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        await using var aabentAnker = new SqliteConnection(connectionString);
        await aabentAnker.OpenAsync();
        var analyseId = Guid.NewGuid();
        await OpretDatabaseAsync(connectionString, OpretDokument(analyseId));

        var handler = new VentendeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        var analysator = new OllamaDokumentAnalysator(httpClient, OpretKonfiguration(900));
        using var provider = OpretProvider(connectionString, analysator);
        var koe = provider.GetRequiredService<AnalyseKoe>();
        var tjeneste = OpretTjeneste(provider, koe);

        await tjeneste.StartAsync(CancellationToken.None);
        koe.LaegIKoe(analyseId);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await handler.KaldModtaget.Task.WaitAsync(timeout.Token);
        await VentPaaStatusAsync(connectionString, analyseId, AnalyseStatus.IGang, timeout.Token);

        await tjeneste.StopAsync(CancellationToken.None);

        Assert.Equal(AnalyseStatus.IGang, await HentStatusAsync(connectionString, analyseId));
    }

    private static async Task OpretDatabaseAsync(
        string connectionString,
        Dokument dokument)
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;
        await using var context = new ByggevaernetDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Add(dokument);
        await context.SaveChangesAsync();
    }

    private static ServiceProvider OpretProvider(
        string connectionString,
        IDokumentAnalysator analysator) =>
        new ServiceCollection()
            .AddLogging()
            .AddDbContext<ByggevaernetDbContext>(options => options.UseSqlite(connectionString))
            .AddSingleton<AnalyseKoe>()
            .AddSingleton<IDokumentAnalysator>(analysator)
            .BuildServiceProvider();

    private static AnalyseBaggrundstjeneste OpretTjeneste(
        ServiceProvider provider,
        AnalyseKoe koe) =>
        new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            koe,
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AnalyseBaggrundstjeneste>>());

    private static IConfiguration OpretKonfiguration(int timeoutSekunder) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ollama:Adresse"] = "http://localhost:11434",
            ["Ollama:Model"] = "qwen3.5:4b",
            ["Ollama:Kontekstvindue"] = "16384",
            ["Ollama:Temperatur"] = "0",
            ["Ollama:Think"] = "false",
            ["Ollama:TimeoutSekunder"] = timeoutSekunder.ToString()
        }).Build();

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
            Sider = [new Side { Sidenummer = 1, Tekst = "Dokumenttekst." }],
            Analyse = new Analyse
            {
                Id = analyseId,
                Oprettet = DateTimeOffset.UtcNow,
                Status = AnalyseStatus.Afventer
            }
        };

    private static async Task VentPaaStatusAsync(
        string connectionString,
        Guid analyseId,
        AnalyseStatus forventet,
        CancellationToken cancellationToken)
    {
        while (await HentStatusAsync(connectionString, analyseId) != forventet)
        {
            await Task.Delay(20, cancellationToken);
        }
    }

    private static async Task<AnalyseStatus> HentStatusAsync(
        string connectionString,
        Guid analyseId)
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;
        await using var context = new ByggevaernetDbContext(options);
        return await context.Analyser
            .Where(analyse => analyse.Id == analyseId)
            .Select(analyse => analyse.Status)
            .SingleAsync();
    }

    private static async Task<string?> HentFejlbeskedAsync(
        string connectionString,
        Guid analyseId)
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connectionString)
            .Options;
        await using var context = new ByggevaernetDbContext(options);
        return await context.Analyser
            .Where(analyse => analyse.Id == analyseId)
            .Select(analyse => analyse.Fejlbesked)
            .SingleAsync();
    }

    private sealed class VentendeHttpMessageHandler : HttpMessageHandler
    {
        public TaskCompletionSource KaldModtaget { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int AntalKald { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            AntalKald++;
            KaldModtaget.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}

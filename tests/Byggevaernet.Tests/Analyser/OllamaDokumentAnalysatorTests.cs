using System.Net;
using System.Text.Json;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.Extensions.Configuration;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public sealed class OllamaDokumentAnalysatorTests
{
    [Fact]
    public async Task ADR_0010_SenderKorrektOllamaChatRequest()
    {
        const string dokumenttekst = "[SIDE 1]\nPræcis dokumenttekst.";
        var handler = new SvarendeHttpMessageHandler();
        using var client = new HttpClient(handler);

        await OpretAnalysator(client).AnalyserAsync(dokumenttekst, CancellationToken.None);

        using var request = JsonDocument.Parse(handler.SidsteRequest);
        var rod = request.RootElement;
        Assert.EndsWith("/api/chat", handler.SidsteUri);
        Assert.Equal("qwen3.5:4b", rod.GetProperty("model").GetString());
        Assert.False(rod.GetProperty("stream").GetBoolean());
        Assert.False(rod.GetProperty("think").GetBoolean());
        Assert.Equal(JsonValueKind.Object, rod.GetProperty("format").ValueKind);
        Assert.Equal(16384, rod.GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Equal(0, rod.GetProperty("options").GetProperty("temperature").GetDouble());
        var messages = rod.GetProperty("messages");
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal(
            File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory, "prompts", "dokumentanalyse.systemprompt.txt"))
                .ReplaceLineEndings("\n"),
            messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal(dokumenttekst, messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task OllamaDokumentAnalysator_GyldigtSvarMapperAlleFelter()
    {
        const string raaModelsvar =
            "{\"deadlines\":[{\"beskrivelse\":\"Betalingsfrist\",\"fristtype\":\"relativ\",\"haendelse\":\"Modtagelse af faktura\",\"antal\":5,\"enhed\":\"hverdage\",\"side\":1,\"citat\":\"Betaling forfalder efter faktura.\"}],\"oekonomi\":[{\"beskrivelse\":\"Tilslutningsafgift\",\"forklaring\":\"Husbyggeren skal selv betale en ekstra udgift.\",\"side\":2,\"citat\":\"Tilslutningsafgifter er ikke inkluderet.\"}]}";
        using var client = new HttpClient(new SvarendeHttpMessageHandler(raaModelsvar));

        var resultat = await OpretAnalysator(client).AnalyserAsync(
            "[SIDE 1]\nBetaling forfalder efter faktura.\n[SIDE 2]\nTilslutningsafgifter er ikke inkluderet.",
            CancellationToken.None);

        var frist = Assert.Single(resultat.Frister);
        Assert.Equal("Betalingsfrist", frist.Beskrivelse);
        Assert.Equal("Betaling forfalder efter faktura.", frist.Citat);
        Assert.Equal(1, frist.Sidenummer);
        Assert.Equal(Fristtype.Relativ, frist.Fristtype);
        Assert.Equal("Modtagelse af faktura", frist.Haendelse);
        Assert.Equal(5, frist.Antal);
        Assert.Equal(Enhed.Hverdage, frist.Enhed);
        var forhold = Assert.Single(resultat.OekonomiskeForhold);
        Assert.Equal("Tilslutningsafgift", forhold.Beskrivelse);
        Assert.Equal("Tilslutningsafgifter er ikke inkluderet.", forhold.Citat);
        Assert.Equal(2, forhold.Sidenummer);
        Assert.Equal("Husbyggeren skal selv betale en ekstra udgift.", forhold.Forklaring);
        Assert.Equal(raaModelsvar, resultat.RaaModelsvar);
    }

    [Fact]
    public async Task ADR_0010_OverskriderKontekstUdenHttpKald()
    {
        var handler = new SvarendeHttpMessageHandler();
        using var client = new HttpClient(handler);

        await Assert.ThrowsAsync<DokumentAnalyseKontekstOverskredetException>(() =>
            OpretAnalysator(client, kontekstvindue: 1)
                .AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));

        Assert.Equal(0, handler.AntalKald);
    }

    [Fact]
    public void ADR_0010_FemtenSiderMed760TegnBeregnerEstimatMedDenFaktiskeSystemprompt()
    {
        var systemprompt = File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory, "prompts", "dokumentanalyse.systemprompt.txt"))
            .ReplaceLineEndings("\n");
        var dokumenttekst = string.Join("\n", Enumerable.Range(1, 15)
            .Select(side => $"[SIDE {side}]\n{new string('A', 760)}"));
        var estimat = OllamaDokumentAnalysator.BeregnTokenestimat(systemprompt, dokumenttekst);

        Assert.True(estimat <= 16384, $"Tokenestimatet var {estimat}, men må højst være 16384.");
    }

    [Fact]
    public async Task US_2_5_Kriterie3_ForbindelsesfejlGiverSaerskiltUndtagelse()
    {
        using var client = new HttpClient(new ForbindelsesfejlHandler());

        await Assert.ThrowsAsync<DokumentAnalyseForbindelsesException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));
    }

    [Fact]
    public async Task US_2_5_Kriterie3_StatuskodeUdenFor2xxGiverForbindelsesundtagelse()
    {
        using var client = new HttpClient(new StatuskodeHandler(HttpStatusCode.ServiceUnavailable));

        await Assert.ThrowsAsync<DokumentAnalyseForbindelsesException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));
    }

    [Fact]
    public async Task US_2_5_Kriterie3_UgyldigJsonFraModelBaererRaaModelsvar()
    {
        const string raaModelsvar = "{\"deadlines\":[}";
        using var client = new HttpClient(new SvarendeHttpMessageHandler(raaModelsvar));

        var undtagelse = await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));

        Assert.Equal(raaModelsvar, undtagelse.RaaModelsvar);
        Assert.DoesNotContain(raaModelsvar, undtagelse.Message);
        Assert.DoesNotContain(raaModelsvar, undtagelse.ToString());
    }

    [Fact]
    public async Task US_2_5_Kriterie3_UgyldigYdreOllamaJsonBaererRaaModelsvar()
    {
        const string raaHttpSvar = "{\"message\":";
        using var client = new HttpClient(new RaaHttpSvarHandler(raaHttpSvar));

        var undtagelse = await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));

        Assert.Equal(raaHttpSvar, undtagelse.RaaModelsvar);
    }

    [Fact]
    public async Task US_2_5_Kriterie3_GyldigYdreOllamaJsonUdenMessageAfvises()
    {
        const string raaHttpSvar = "{\"done\":true}";
        using var client = new HttpClient(new RaaHttpSvarHandler(raaHttpSvar));

        var undtagelse = await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));

        Assert.Equal(raaHttpSvar, undtagelse.RaaModelsvar);
    }

    [Theory]
    [InlineData("root mangler felt", "{\"deadlines\":[]}")]
    [InlineData("root har ukendt felt", "{\"deadlines\":[],\"oekonomi\":[],\"ukendt\":1}")]
    [InlineData("deadlines er ikke liste", "{\"deadlines\":{},\"oekonomi\":[]}")]
    [InlineData("frist mangler felt", "{\"deadlines\":[{\"fristtype\":\"absolut\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("frist har ukendt felt", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"absolut\",\"side\":1,\"citat\":\"C\",\"ukendt\":1}],\"oekonomi\":[]}")]
    [InlineData("økonomi mangler felt", "{\"deadlines\":[],\"oekonomi\":[{\"beskrivelse\":\"B\",\"side\":1,\"citat\":\"C\"}]}")]
    [InlineData("økonomi har ukendt felt", "{\"deadlines\":[],\"oekonomi\":[{\"beskrivelse\":\"B\",\"forklaring\":\"F\",\"side\":1,\"citat\":\"C\",\"ukendt\":1}]}")]
    [InlineData("enum er tal", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":1,\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("enhed er ukendt", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"haendelse\":\"H\",\"antal\":1,\"enhed\":\"aar\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("enhed er tal", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"haendelse\":\"H\",\"antal\":1,\"enhed\":1,\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("side er nul", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"absolut\",\"side\":0,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("antal er nul", "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"haendelse\":\"H\",\"antal\":0,\"enhed\":\"dage\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("et fund er ugyldigt", "{\"deadlines\":[{\"beskrivelse\":\"Gyldig\",\"fristtype\":\"absolut\",\"side\":1,\"citat\":\"C\"},{\"beskrivelse\":\"Ugyldig\",\"fristtype\":1,\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    public async Task US_2_5_Kriterie3_SkemabrudAfvisesForAlleFundtyper(
        string _,
        string raaModelsvar)
    {
        using var client = new HttpClient(new SvarendeHttpMessageHandler(raaModelsvar));

        await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));
    }

    [Fact]
    public async Task US_2_5_Kriterie3_RelativFristUdenHaendelseAfvises()
    {
        const string svar = "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}";
        using var client = new HttpClient(new SvarendeHttpMessageHandler(svar));

        await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));
    }

    [Theory]
    [InlineData("{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"haendelse\":\"H\",\"antal\":5,\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    [InlineData("{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"relativ\",\"haendelse\":\"H\",\"enhed\":\"dage\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}")]
    public async Task US_2_5_Kriterie3_EnkeltstaaendeAntalEllerEnhedAfvises(string svar)
    {
        using var client = new HttpClient(new SvarendeHttpMessageHandler(svar));

        await Assert.ThrowsAsync<UgyldigtDokumentAnalyseSvarException>(() =>
            OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None));
    }

    [Fact]
    public async Task OllamaDokumentAnalysator_SenderSystempromptMedUnixLinjeskift()
    {
        var handler = new SvarendeHttpMessageHandler();
        using var client = new HttpClient(handler);

        await OpretAnalysator(client).AnalyserAsync("[SIDE 1]\nTekst.", CancellationToken.None);

        using var request = JsonDocument.Parse(handler.SidsteRequest);
        var systemprompt = request.RootElement.GetProperty("messages")[0]
            .GetProperty("content").GetString();
        Assert.DoesNotContain("\r\n", systemprompt);
    }

    [Fact]
    public void ADR_0003_SkemaFjernerDatoOgBevarerAlleEnheder()
    {
        using var dokument = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "prompts", "dokumentanalyse.schema.json")));
        var egenskaber = dokument.RootElement.GetProperty("properties")
            .GetProperty("deadlines").GetProperty("items").GetProperty("properties");

        Assert.False(egenskaber.TryGetProperty("dato", out _));
        Assert.Equal(
            ["dage", "uger", "maaneder", "hverdage", "arbejdsdage"],
            egenskaber.GetProperty("enhed").GetProperty("enum")
                .EnumerateArray().Select(value => value.GetString()!).ToArray());
    }

    [Fact]
    public async Task US_4_1_Kriterie4_AbsolutFristKanMangleRelativeFelter()
    {
        const string svar = "{\"deadlines\":[{\"beskrivelse\":\"B\",\"fristtype\":\"absolut\",\"side\":1,\"citat\":\"C\"}],\"oekonomi\":[]}";
        using var client = new HttpClient(new SvarendeHttpMessageHandler(svar));

        var resultat = await OpretAnalysator(client).AnalyserAsync(
            "[SIDE 1]\nTekst.", CancellationToken.None);

        var frist = Assert.Single(resultat.Frister);
        Assert.Null(frist.Haendelse);
        Assert.Null(frist.Antal);
        Assert.Null(frist.Enhed);
    }

    [Fact]
    public void DokumentAnalyseResultat_ToStringIndeholderIkkeRaaModelsvar()
    {
        const string raaModelsvar = "{\"deadlines\":[],\"oekonomi\":[]}";
        var resultat = new DokumentAnalyseResultat([], []) { RaaModelsvar = raaModelsvar };

        Assert.DoesNotContain(raaModelsvar, resultat.ToString());
    }

    private static OllamaDokumentAnalysator OpretAnalysator(
        HttpClient client,
        int kontekstvindue = 16384) =>
        new(client, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ollama:Adresse"] = "http://localhost:11434",
            ["Ollama:Model"] = "qwen3.5:4b",
            ["Ollama:Kontekstvindue"] = kontekstvindue.ToString(),
            ["Ollama:Temperatur"] = "0",
            ["Ollama:Think"] = "false",
            ["Ollama:TimeoutSekunder"] = "900"
        }).Build());

    private sealed class SvarendeHttpMessageHandler(
        string raaModelsvar = "{\"deadlines\":[],\"oekonomi\":[]}") : HttpMessageHandler
    {
        public int AntalKald { get; private set; }
        public string SidsteRequest { get; private set; } = string.Empty;
        public string SidsteUri { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            AntalKald++;
            SidsteRequest = await request.Content!.ReadAsStringAsync(cancellationToken);
            SidsteUri = request.RequestUri!.ToString();
            var httpSvar = JsonSerializer.Serialize(new
            {
                model = "qwen3.5:4b",
                message = new { role = "assistant", content = raaModelsvar },
                done = true
            });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(httpSvar)
            };
        }
    }

    private sealed class RaaHttpSvarHandler(string svar) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(svar)
            });
    }

    private sealed class StatuskodeHandler(HttpStatusCode statuskode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statuskode));
    }

    private sealed class ForbindelsesfejlHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            throw new HttpRequestException("forbindelsesfejl");
    }
}

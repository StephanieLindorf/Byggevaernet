using System.Net;
using System.Text;
using System.Text.Json;
using Byggevaernet.Evaluering;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.Extensions.Configuration;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Evaluering;

public sealed class EvalueringsKoererTests
{
    [Fact]
    public async Task EvalueringsKoerer_ManglendeOgNullFelterBehandlesEns()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            """{"fund":[{"id":"F1","fundtype":"frist","side":1,"citat":"Citat A.","fristtype":"absolut"},{"id":"O1","fundtype":"oekonomi","side":1,"citat":"Økonomi A."}],"ikkeFund":[]}""");
        testdata.Skriv(
            "02_b",
            ["Dokument 02_b med mere end tyve tegn."],
            """{"fund":[{"id":"F1","fundtype":"frist","side":1,"citat":"Citat A.","fristtype":"absolut","haendelse":null,"antal":null,"enhed":null},{"id":"O1","fundtype":"oekonomi","side":1,"citat":"Økonomi A."}],"ikkeFund":[]}""");

        var resultater = await KoerAlle(
            testdata,
            new FakeAnalysator(DokumentAnalyseResultat.Tomt));

        Assert.Equal(resultater[0].Facitfund, resultater[1].Facitfund);
        Assert.Null(resultater[0].Facitfund[0].Haendelse);
        Assert.Null(resultater[0].Facitfund[0].Antal);
        Assert.Null(resultater[0].Facitfund[0].Enhed);
    }

    [Fact]
    public async Task EvalueringsKoerer_CaseInsensitiveFacitvaerdierOversaettes()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            """{"fund":[{"id":"F1","fundtype":"FRIST","side":1,"citat":"Citat","fristtype":"Relativ","haendelse":"start","antal":2,"enhed":"Arbejdsdage"},{"id":"O1","fundtype":"OeKoNoMi","side":1,"citat":"Økonomi"}],"ikkeFund":[]}""");

        var fund = (await KoerAlle(
            testdata,
            new FakeAnalysator(DokumentAnalyseResultat.Tomt)))[0].Facitfund;

        Assert.Equal(2, fund.Count);
        Assert.Equal(EvalueringsFundtype.Frist, fund[0].Fundtype);
        Assert.Equal(Fristtype.Relativ, fund[0].Fristtype);
        Assert.Equal(Enhed.Arbejdsdage, fund[0].Enhed);
        Assert.Equal(EvalueringsFundtype.OekonomiskForhold, fund[1].Fundtype);
    }

    [Theory]
    [InlineData("""{"fund":[{"fundtype":"frist","side":1,"citat":"x","fristtype":"absolut"}],"ikkeFund":[]}""")]
    [InlineData("""{"fund":[{"id":"x","side":1,"citat":"x","fristtype":"absolut"}],"ikkeFund":[]}""")]
    [InlineData("""{"fund":[{"id":"x","fundtype":"frist","side":1,"fristtype":"absolut"}],"ikkeFund":[]}""")]
    [InlineData("""{"fund":[{"id":"x","fundtype":"frist","citat":"x","fristtype":"absolut"}],"ikkeFund":[]}""")]
    [InlineData("""{"fund":[{"id":"x","fundtype":"frist","side":1,"citat":"x"}],"ikkeFund":[]}""")]
    [InlineData("""{"fund":[],"ikkeFund":[{"side":1,"citat":"x"}]}""")]
    [InlineData("""{"fund":[],"ikkeFund":[{"side":1,"begrundelse":"x"}]}""")]
    [InlineData("""{"fund":[{"id":"x","fundtype":"frist","side":0,"citat":"x","fristtype":"absolut"}],"ikkeFund":[]}""")]
    public async Task EvalueringsKoerer_ManglendePaakraevetFeltEllerUgyldigSideStopper(
        string facit)
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            facit);

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(
                testdata,
                new FakeAnalysator(DokumentAnalyseResultat.Tomt)));

        Assert.Contains("01_a.facit.json", fejl.Message);
    }

    [Theory]
    [InlineData("ukendt", "absolut", null)]
    [InlineData("frist", "ukendt", null)]
    [InlineData("frist", "absolut", "ukendt")]
    public async Task EvalueringsKoerer_UkendtFacitvaerdiStopperMedFilnavn(
        string fundtype,
        string fristtype,
        string? enhed)
    {
        using var testdata = Testdata.Opret();
        var enhedFelt = enhed is null
            ? ""
            : $",\"enhed\":\"{enhed}\"";
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            $$"""{"fund":[{"id":"F1","fundtype":"{{fundtype}}","side":1,"citat":"Citat","fristtype":"{{fristtype}}"{{enhedFelt}}}],"ikkeFund":[]}""");

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(
                testdata,
                new FakeAnalysator(DokumentAnalyseResultat.Tomt)));

        Assert.Contains("01_a.facit.json", fejl.Message);
        Assert.Contains("Ukendt", fejl.Message);
    }

    [Fact]
    public async Task EvalueringsKoerer_DobbeltFacitIdStopperMedFilnavn()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            """{"fund":[{"id":"F1","fundtype":"frist","side":1,"citat":"A","fristtype":"absolut"},{"id":"F1","fundtype":"frist","side":1,"citat":"B","fristtype":"absolut"}],"ikkeFund":[]}""");

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(
                testdata,
                new FakeAnalysator(DokumentAnalyseResultat.Tomt)));

        Assert.Contains("01_a.facit.json", fejl.Message);
    }

    [Fact]
    public async Task EvalueringsKoerer_PdfUdenFacitStopper()
    {
        using var testdata = Testdata.Opret();
        testdata.SkrivPdf(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."]);

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(
                testdata,
                new FakeAnalysator(DokumentAnalyseResultat.Tomt)));

        Assert.Contains("01_a.pdf", fejl.Message);
    }

    [Fact]
    public async Task EvalueringsKoerer_FacitUdenPdfStopper()
    {
        using var testdata = Testdata.Opret();
        testdata.SkrivFacit("01_a", Facit());

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(
                testdata,
                new FakeAnalysator(DokumentAnalyseResultat.Tomt)));

        Assert.Contains("01_a.facit.json", fejl.Message);
    }

    [Fact]
    public async Task EvalueringsKoerer_SenereFacitfejlKalderIkkeAnalysatoren()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());
        testdata.Skriv(
            "02_b",
            ["Dokument 02_b med mere end tyve tegn."],
            """{"fund":[{"id":"F1","fundtype":"ukendt","side":1,"citat":"x"}],"ikkeFund":[]}""");
        var analysator = new FakeAnalysator(DokumentAnalyseResultat.Tomt);

        var fejl = await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(testdata, analysator));

        Assert.Contains("02_b.facit.json", fejl.Message);
        Assert.Equal(0, analysator.AntalKald);
    }

    [Fact]
    public async Task EvalueringsKoerer_AndreFilerIgnoreres()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());
        File.WriteAllText(Path.Combine(testdata.Sti, "notat.txt"), "notat");
        File.WriteAllText(Path.Combine(testdata.Sti, "notat.md"), "notat");
        File.WriteAllText(Path.Combine(testdata.Sti, "notat.py"), "notat");

        Assert.Single(await KoerAlle(
            testdata,
            new FakeAnalysator(DokumentAnalyseResultat.Tomt)));
    }

    [Fact]
    public async Task EvalueringsKoerer_IkketomOutputmappeStopperUdenAnalysatorKald()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());
        Directory.CreateDirectory(testdata.Output);
        File.WriteAllText(
            Path.Combine(testdata.Output, "eksisterende.txt"),
            "eksisterende");
        var analysator = new FakeAnalysator(DokumentAnalyseResultat.Tomt);

        await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(testdata, analysator));

        Assert.Equal(0, analysator.AntalKald);
    }

    [Fact]
    public async Task EvalueringsKoerer_AfviserIkkeAnalyserbarPdfUdenAnalysatorKald()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv("01_a", ["For kort"], Facit());
        var analysator = new FakeAnalysator(DokumentAnalyseResultat.Tomt);

        await Assert.ThrowsAsync<EvalueringsInputException>(() =>
            KoerAlle(testdata, analysator));

        Assert.Equal(0, analysator.AntalKald);
    }

    [Fact]
    public void EvalueringsKonfiguration_IgnorererDevelopmentFil()
    {
        using var testdata = Testdata.Opret();
        Directory.CreateDirectory(Path.Combine(testdata.Sti, "prompts"));
        File.WriteAllText(
            Path.Combine(testdata.Sti, "appsettings.json"),
            """{"Ollama":{"Model":"rigtig"}}""");
        File.WriteAllText(
            Path.Combine(testdata.Sti, "appsettings.Development.json"),
            """{"Ollama":{"Model":"forkert"}}""");
        File.WriteAllText(
            Path.Combine(testdata.Sti, "prompts", "dokumentanalyse.systemprompt.txt"),
            "prompt");
        File.WriteAllText(
            Path.Combine(testdata.Sti, "prompts", "dokumentanalyse.schema.json"),
            "{}");

        Assert.Equal(
            "rigtig",
            EvalueringsKonfiguration.Indlaes(testdata.Sti)["Ollama:Model"]);
    }

    [Fact]
    public void EvalueringsKonfiguration_ManglendeOllamaSektionStopper()
    {
        using var testdata = Testdata.Opret();
        Directory.CreateDirectory(Path.Combine(testdata.Sti, "prompts"));
        File.WriteAllText(
            Path.Combine(testdata.Sti, "appsettings.json"),
            "{}");
        File.WriteAllText(
            Path.Combine(testdata.Sti, "prompts", "dokumentanalyse.systemprompt.txt"),
            "prompt");
        File.WriteAllText(
            Path.Combine(testdata.Sti, "prompts", "dokumentanalyse.schema.json"),
            "{}");

        var fejl = Assert.Throws<EvalueringsInputException>(
            () => EvalueringsKonfiguration.Indlaes(testdata.Sti));
        Assert.Contains("Ollama", fejl.Message);
    }

    [Fact]
    public async Task EvalueringsKoerer_UgyldigtJsonGemmerRaasvarUdenBOM()
    {
        using var testdata = Testdata.Opret();
        const string modelsvar = """{"deadlines":[} æøå""";
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());
        using var client = new HttpClient(new OllamaSvarHandler(modelsvar));

        var resultater = await KoerAlle(
            testdata,
            new OllamaDokumentAnalysator(client, OllamaKonfiguration()));

        Assert.Equal(EvalueringsUdfald.UgyldigtSvar, resultater.Single().Udfald);
        Assert.Equal(
            Encoding.UTF8.GetBytes(modelsvar),
            await File.ReadAllBytesAsync(
                Path.Combine(testdata.Output, "01_a.raasvar.txt")));
    }

    [Fact]
    public async Task EvalueringsKoerer_GyldigtSvarGemmerRaasvar()
    {
        using var testdata = Testdata.Opret();
        const string modelsvar =
            """{"deadlines":[{"beskrivelse":"Frist æøå","fristtype":"relativ","haendelse":"start","antal":2,"enhed":"arbejdsdage","side":2,"citat":"Frist paa side to."}],"oekonomi":[{"beskrivelse":"Økonomi","forklaring":"Husbyggeren betaler æøå.","side":1,"citat":"Oekonomi paa side et."}]}""";
        testdata.Skriv(
            "01_a",
            [
                "Oekonomi paa side et. Mere end tyve tegn.",
                "Frist paa side to. Mere end tyve tegn."
            ],
            Facit());
        using var client = new HttpClient(new OllamaSvarHandler(modelsvar));

        var resultat = (await KoerAlle(
            testdata,
            new OllamaDokumentAnalysator(client, OllamaKonfiguration()))).Single();

        Assert.Equal(EvalueringsUdfald.Gyldigt, resultat.Udfald);
        Assert.Equal(2, resultat.Modelfund.Count);
        Assert.Equal(2, resultat.Modelfund[0].Sidenummer);
        Assert.Equal(Fristtype.Relativ, resultat.Modelfund[0].Fristtype);
        Assert.Equal(
            EvalueringsFundtype.OekonomiskForhold,
            resultat.Modelfund[1].Fundtype);
        Assert.Null(resultat.Modelfund[1].Fristtype);
        Assert.Equal(
            Encoding.UTF8.GetBytes(modelsvar),
            await File.ReadAllBytesAsync(
                Path.Combine(testdata.Output, "01_a.raasvar.txt")));
    }

    [Fact]
    public async Task EvalueringsKoerer_TimeoutGemmerIkkeRaasvar()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new UndtagelsesAnalysator(new DokumentAnalyseTimeoutException()))).Single();

        Assert.Equal(EvalueringsUdfald.Timeout, resultat.Udfald);
        Assert.Empty(resultat.Modelfund);
        Assert.False(File.Exists(
            Path.Combine(testdata.Output, "01_a.raasvar.txt")));
    }

    [Fact]
    public async Task EvalueringsKoerer_RegistrererUgyldigtSvar()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new UndtagelsesAnalysator(
                new UgyldigtDokumentAnalyseSvarException("{}")))).Single();

        Assert.Equal(EvalueringsUdfald.UgyldigtSvar, resultat.Udfald);
        Assert.Empty(resultat.Modelfund);
    }

    [Fact]
    public async Task EvalueringsKoerer_RegistrererTimeout()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new UndtagelsesAnalysator(new DokumentAnalyseTimeoutException()))).Single();

        Assert.Equal(EvalueringsUdfald.Timeout, resultat.Udfald);
    }

    [Fact]
    public async Task EvalueringsKoerer_RegistrererKontekstOverskredet()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new UndtagelsesAnalysator(
                new DokumentAnalyseKontekstOverskredetException()))).Single();

        Assert.Equal(EvalueringsUdfald.KontekstOverskredet, resultat.Udfald);
        Assert.Empty(resultat.Modelfund);
    }

    [Fact]
    public async Task EvalueringsKoerer_ForbindelsesfejlStopperKoerslen()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());

        await Assert.ThrowsAsync<DokumentAnalyseForbindelsesException>(() =>
            KoerAlle(
                testdata,
                new UndtagelsesAnalysator(
                    new DokumentAnalyseForbindelsesException())));
    }

    [Fact]
    public async Task EvalueringsKoerer_AnnulleringGiverIkkeTimeout()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Dokument 01_a med mere end tyve tegn."],
            Facit());
        using var cancellationSource = new CancellationTokenSource();
        var handler = new VentendeOllamaHandler();
        using var client = new HttpClient(handler);
        var koerer = new EvalueringsKoerer(
            new OllamaDokumentAnalysator(client, OllamaKonfiguration()),
            testdata.Sti,
            testdata.Output,
            TextWriter.Null);

        var opgave = koerer.KoerAsync(cancellationSource.Token);
        await handler.KaldModtaget.Task.WaitAsync(TimeSpan.FromSeconds(10));
        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => opgave);
        Assert.False(File.Exists(
            Path.Combine(testdata.Output, "01_a.raasvar.txt")));
    }

    [Fact]
    public async Task EvalueringsKoerer_CitatPaaAngivetSideErVerificeret()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            [
                "Side et med mere end tyve tegn.",
                "Citat paa side to. Denne side har nok tekst."
            ],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new FakeAnalysator(new(
                [
                    new(
                        "Frist",
                        "Citat paa side to.",
                        2,
                        Fristtype.Relativ,
                        "start",
                        2,
                        Enhed.Dage)
                ],
                [])))).Single();
        var fund = Assert.Single(resultat.Modelfund);

        Assert.Equal(EvalueringsFundtype.Frist, fund.Fundtype);
        Assert.Equal("Citat paa side to.", fund.Citat);
        Assert.Equal(2, fund.Sidenummer);
        Assert.Equal(Fristtype.Relativ, fund.Fristtype);
        Assert.True(fund.Verificeret);
    }

    [Fact]
    public async Task EvalueringsKoerer_VerificererKunCitatPaaAngivetSide()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            [
                "Citat A. Citat B. Side et har mere end tyve tegn.",
                "Anden side har mere end tyve tegn."
            ],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new FakeAnalysator(new(
                [
                    new("A", "Citat A.", 1, Fristtype.Absolut, null, null, null),
                    new("B", "Citat B.", 2, Fristtype.Absolut, null, null, null),
                    new("C", "Citat C.", 9, Fristtype.Absolut, null, null, null)
                ],
                [])))).Single();

        Assert.Equal(
            [true, false, false],
            resultat.Modelfund.Select(fund => fund.Verificeret));
    }

    [Fact]
    public async Task EvalueringsKoerer_ModelfundSorteresMedFristerFoerst()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            [
                "Side et har mere end tyve tegn.",
                "Side to har mere end tyve tegn."
            ],
            Facit());

        var resultat = (await KoerAlle(
            testdata,
            new FakeAnalysator(new(
                [
                    new("F2", "F2", 2, Fristtype.Absolut, null, null, null),
                    new("F1", "F1", 1, Fristtype.Absolut, null, null, null)
                ],
                [
                    new("O2", "O2", 2, "forklaring"),
                    new("O1", "O1", 1, "forklaring")
                ])))).Single();

        Assert.Equal(
            ["F2", "F1", "O2", "O1"],
            resultat.Modelfund.Select(fund => fund.Citat));
    }

    [Fact]
    public async Task EvalueringsKoerer_DokumenterBehandlesIOrdinalRaekkefoelge()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv("10_c", ["Dokument 10_c med mere end tyve tegn."], Facit());
        testdata.Skriv("02_b", ["Dokument 02_b med mere end tyve tegn."], Facit());
        testdata.Skriv("01_a", ["Dokument 01_a med mere end tyve tegn."], Facit());
        var analysator = new FakeAnalysator(DokumentAnalyseResultat.Tomt);

        await KoerAlle(testdata, analysator);

        Assert.Contains("01_a", analysator.Dokumenttekster[0]);
        Assert.Contains("02_b", analysator.Dokumenttekster[1]);
        Assert.Contains("10_c", analysator.Dokumenttekster[2]);
    }

    [Fact]
    public async Task EvalueringsKoerer_OpsummeringIndeholderIkkeCitatEllerRaasvar()
    {
        using var testdata = Testdata.Opret();
        testdata.Skriv(
            "01_a",
            ["Citat A. Mere end tyve tegn."],
            Facit());
        var opsummering = new StringWriter();
        var koerer = new EvalueringsKoerer(
            new FakeAnalysator(new(
                [
                    new("Fund", "Citat A.", 1, Fristtype.Absolut, null, null, null)
                ],
                [])
            {
                RaaModelsvar = "hemmeligt råsvar"
            }),
            testdata.Sti,
            testdata.Output,
            opsummering);

        await koerer.KoerAsync();

        Assert.DoesNotContain("Citat A.", opsummering.ToString());
        Assert.DoesNotContain("hemmeligt råsvar", opsummering.ToString());
    }

    private static string Facit() =>
        """{"fund":[{"id":"F1","fundtype":"frist","side":1,"citat":"Citat A.","fristtype":"absolut"}],"ikkeFund":[]}""";

    private static IConfiguration OllamaKonfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ollama:Adresse"] = "http://localhost:11434",
            ["Ollama:Model"] = "test",
            ["Ollama:Kontekstvindue"] = "16384",
            ["Ollama:Temperatur"] = "0",
            ["Ollama:Think"] = "false",
            ["Ollama:TimeoutSekunder"] = "10"
        }).Build();

    private static async Task<IReadOnlyList<EvalueringsDokumentResultat>> KoerAlle(
        Testdata testdata,
        IDokumentAnalysator analysator) =>
        await new EvalueringsKoerer(
            analysator,
            testdata.Sti,
            testdata.Output,
            TextWriter.Null).KoerAsync();

    private sealed class FakeAnalysator(DokumentAnalyseResultat resultat)
        : IDokumentAnalysator
    {
        public int AntalKald { get; private set; }

        public List<string> Dokumenttekster { get; } = [];

        public Task<DokumentAnalyseResultat> AnalyserAsync(
            string dokumenttekst,
            CancellationToken cancellationToken)
        {
            AntalKald++;
            Dokumenttekster.Add(dokumenttekst);
            return Task.FromResult(resultat);
        }
    }

    private sealed class UndtagelsesAnalysator(Exception undtagelse)
        : IDokumentAnalysator
    {
        public Task<DokumentAnalyseResultat> AnalyserAsync(
            string dokumenttekst,
            CancellationToken cancellationToken) =>
            Task.FromException<DokumentAnalyseResultat>(undtagelse);
    }

    private sealed class OllamaSvarHandler(string modelsvar)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var svar = JsonSerializer.Serialize(new
            {
                message = new { content = modelsvar }
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    svar,
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }

    private sealed class VentendeOllamaHandler : HttpMessageHandler
    {
        public TaskCompletionSource KaldModtaget { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            KaldModtaget.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class Testdata(string sti) : IDisposable
    {
        public string Sti { get; } = sti;

        public string Output => Path.Combine(Sti, "output");

        public static Testdata Opret() =>
            new(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

        public void Skriv(
            string navn,
            IReadOnlyList<string> sidetekster,
            string facit)
        {
            SkrivPdf(navn, sidetekster);
            SkrivFacit(navn, facit);
        }

        public void SkrivPdf(
            string navn,
            IReadOnlyList<string> sidetekster)
        {
            Directory.CreateDirectory(Sti);
            var bygger = new PdfDocumentBuilder();
            var skrifttype =
                bygger.AddStandard14Font(Standard14Font.Helvetica);

            foreach (var tekst in sidetekster)
            {
                var side = bygger.AddPage(PageSize.A4, true);
                side.AddText(
                    tekst,
                    12,
                    new PdfPoint(72, 720),
                    skrifttype);
            }

            File.WriteAllBytes(
                Path.Combine(Sti, $"{navn}.pdf"),
                bygger.Build());
        }

        public void SkrivFacit(string navn, string facit)
        {
            Directory.CreateDirectory(Sti);
            File.WriteAllText(
                Path.Combine(Sti, $"{navn}.facit.json"),
                facit);
        }

        public void Dispose()
        {
            if (Directory.Exists(Sti))
            {
                Directory.Delete(Sti, recursive: true);
            }
        }
    }
}

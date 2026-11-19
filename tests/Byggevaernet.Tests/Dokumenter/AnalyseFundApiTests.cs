using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Byggevaernet.Api.Data;
using Byggevaernet.Api.Models;
using Byggevaernet.Api.Services;
using Byggevaernet.Shared.Brugerkonto;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Analyser;
using Byggevaernet.Tests.Brugerkonto;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Byggevaernet.Tests.Dokumenter;

public sealed class AnalyseFundApiTests
{
    [Fact]
    public async Task US_4_1_Kriterie1_AnalyseApiReturnererFristerSomSeparateFund()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "frister-separate@example.com");
        var dokumentId = await UploadDokumentAsync(client, "Dette dokument indeholder tekst til analyse.", 2);

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [
                new Frist
                {
                    Beskrivelse = "Sen frist",
                    Citat = "Z-citat",
                    Sidenummer = 2,
                    Verificeret = false,
                    Fristtype = Fristtype.Relativ,
                    Haendelse = "ved aflevering",
                    Antal = 3,
                    Enhed = Enhed.Uger
                },
                new Frist
                {
                    Beskrivelse = "Første frist",
                    Citat = "Z-citat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut,
                    Haendelse = null,
                    Antal = null,
                    Enhed = null
                },
                new Frist
                {
                    Beskrivelse = "Anden frist",
                    Citat = "A-citat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Relativ,
                    Haendelse = "ved overtagelsen",
                    Antal = 1,
                    Enhed = Enhed.Dage
                }
            ]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();

        var frister = resultat!.Frister!;
        Assert.Equal(["A-citat", "Z-citat", "Z-citat"], frister.Select(frist => frist.Citat));
        Assert.Equal("Anden frist", frister[0].Beskrivelse);
        Assert.Equal("A-citat", frister[0].Citat);
        Assert.Equal(1, frister[0].Sidenummer);
        Assert.True(frister[0].Verificeret);
        Assert.Equal(Fristtype.Relativ, frister[0].Fristtype);
        Assert.Equal("ved overtagelsen", frister[0].Haendelse);
        Assert.Equal(1, frister[0].Antal);
        Assert.Equal(Enhed.Dage, frister[0].Enhed);
        Assert.Equal("Første frist", frister[1].Beskrivelse);
        Assert.Equal(1, frister[1].Sidenummer);
        Assert.True(frister[1].Verificeret);
        Assert.Equal(Fristtype.Absolut, frister[1].Fristtype);
        Assert.Null(frister[1].Haendelse);
        Assert.Null(frister[1].Antal);
        Assert.Null(frister[1].Enhed);
        Assert.Equal("Sen frist", frister[2].Beskrivelse);
        Assert.Equal(2, frister[2].Sidenummer);
        Assert.False(frister[2].Verificeret);
        Assert.Equal(Fristtype.Relativ, frister[2].Fristtype);
        Assert.Equal("ved aflevering", frister[2].Haendelse);
        Assert.Equal(3, frister[2].Antal);
        Assert.Equal(Enhed.Uger, frister[2].Enhed);
        Assert.NotNull(resultat.OekonomiskeForhold);
    }

    [Fact]
    public async Task US_4_1_Kriterie3_AnalyseApiReturnererFristersSideOgCitat()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "frister-citat@example.com");
        var dokumentId = await UploadDokumentAsync(client, "Dette dokument indeholder tekst til analyse.", 2);

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Fristbeskrivelse",
                Citat = "Ordret fristcitat",
                Sidenummer = 2,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }],
            [new OekonomiskForhold
            {
                Beskrivelse = "Økonomisk beskrivelse",
                Citat = "Ordret økonomicitat",
                Sidenummer = 2,
                Verificeret = true,
                Forklaring = "Forklaring af konsekvensen"
            }]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var jsonTekst = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(jsonTekst);
        var resultat = JsonSerializer.Deserialize<HentAnalyseFundResponse>(
            jsonTekst,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var frist = Assert.Single(resultat!.Frister!);
        var forhold = Assert.Single(resultat.OekonomiskeForhold!);

        Assert.Equal(2, frist.Sidenummer);
        Assert.Equal("Ordret fristcitat", frist.Citat);
        Assert.Equal(2, forhold.Sidenummer);
        Assert.Equal("Ordret økonomicitat", forhold.Citat);
        Assert.False(FundetEgenskab(json.RootElement, "dato"));
        Assert.False(FundetEgenskab(json.RootElement, "raaModelsvar"));
    }

    [Fact]
    public async Task US_5_1_Kriterie1_AnalyseApiReturnererOekonomiskeForholdMedForklaring()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "oekonomi-felter@example.com");
        var dokumentId = await UploadDokumentAsync(client, "Dette dokument indeholder tekst til analyse.", 2);

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            oekonomiskeForhold:
            [new OekonomiskForhold
            {
                Beskrivelse = "Ekstraarbejde",
                Citat = "Ordret ekstraarbejde",
                Sidenummer = 2,
                Verificeret = false,
                Forklaring = "Husbyggeren kan få en ekstra udgift."
            }]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();
        var forhold = Assert.Single(resultat!.OekonomiskeForhold!);

        Assert.Equal("Ekstraarbejde", forhold.Beskrivelse);
        Assert.Equal("Ordret ekstraarbejde", forhold.Citat);
        Assert.Equal(2, forhold.Sidenummer);
        Assert.False(forhold.Verificeret);
        Assert.Equal("Husbyggeren kan få en ekstra udgift.", forhold.Forklaring);
        Assert.NotNull(resultat.Frister);
    }

    [Fact]
    public async Task US_5_1_Kriterie2_AnalyseApiReturnererFlereOekonomiskeForholdSomSeparateFund()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "oekonomi-separate@example.com");
        var dokumentId = await UploadDokumentAsync(client, "Dette dokument indeholder tekst til analyse.", 2);

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            oekonomiskeForhold:
            [
                new OekonomiskForhold
                {
                    Beskrivelse = "Forhold side two",
                    Citat = "Citat C",
                    Sidenummer = 2,
                    Verificeret = true,
                    Forklaring = "Forklaring C"
                },
                new OekonomiskForhold
                {
                    Beskrivelse = "Forhold side et Z",
                    Citat = "Citat Z",
                    Sidenummer = 1,
                    Verificeret = false,
                    Forklaring = "Forklaring Z"
                },
                new OekonomiskForhold
                {
                    Beskrivelse = "Forhold side et A",
                    Citat = "Citat A",
                    Sidenummer = 1,
                    Verificeret = true,
                    Forklaring = "Forklaring A"
                }
            ]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();

        var forhold = resultat!.OekonomiskeForhold!;
        Assert.Equal(["Citat A", "Citat Z", "Citat C"],
            forhold.Select(forhold => forhold.Citat));
        Assert.Equal("Forhold side et A", forhold[0].Beskrivelse);
        Assert.Equal("Forklaring A", forhold[0].Forklaring);
        Assert.Equal(1, forhold[0].Sidenummer);
        Assert.True(forhold[0].Verificeret);
        Assert.Equal("Forhold side et Z", forhold[1].Beskrivelse);
        Assert.Equal("Forklaring Z", forhold[1].Forklaring);
        Assert.False(forhold[1].Verificeret);
        Assert.Equal("Forhold side two", forhold[2].Beskrivelse);
        Assert.Equal("Forklaring C", forhold[2].Forklaring);
        Assert.Equal(2, forhold[2].Sidenummer);
    }

    public static IEnumerable<object?[]> AnalyseStatusserUdenFaerdigAnalyse =>
    [
        ["Ingen analyse", null],
        ["Afventer", AnalyseStatus.Afventer],
        ["I gang", AnalyseStatus.IGang],
        ["Fejlet", AnalyseStatus.Fejlet]
    ];

    [Theory]
    [MemberData(nameof(AnalyseStatusserUdenFaerdigAnalyse))]
    public async Task AnalyseApi_IngenFaerdigAnalyseGiverIngenFundlister(
        string scenarie,
        AnalyseStatus? status)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            $"ingen-faerdig-{scenarie.GetHashCode()}@example.com");
        var dokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til analyse.");
        if (status is AnalyseStatus analyseStatus)
        {
            await TilfoejAnalyseAsync(factory, dokumentId, analyseStatus);
        }

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();

        Assert.Null(resultat!.Frister);
        Assert.Null(resultat.OekonomiskeForhold);
    }

    [Fact]
    public async Task US_4_1_Kriterie2_AnalyseApiReturnererTomFristlisteForFaerdigAnalyseUdenFund()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "tom-fristliste@example.com");
        var dokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til analyse.");
        await TilfoejAnalyseAsync(factory, dokumentId, AnalyseStatus.Faerdig);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();

        Assert.NotNull(resultat!.Frister);
        Assert.Empty(resultat.Frister);
    }

    [Fact]
    public async Task US_5_1_Kriterie3_AnalyseApiReturnererTomOekonomilisteForFaerdigAnalyseUdenFund()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "tom-oekonomiliste@example.com");
        var dokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til analyse.");
        await TilfoejAnalyseAsync(factory, dokumentId, AnalyseStatus.Faerdig);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resultat = await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>();

        Assert.NotNull(resultat!.OekonomiskeForhold);
        Assert.Empty(resultat.OekonomiskeForhold);
    }

    [Fact]
    public async Task US_4_1_Kriterie5_AnalyseApiReturnererVerificeringsstatusForFrister()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "frist-verifikation@example.com");
        var dokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til analyse.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [
                new Frist
                {
                    Beskrivelse = "Verificeret",
                    Citat = "verificeret citat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Ikke verificeret",
                    Citat = "ikke verificeret citat",
                    Sidenummer = 1,
                    Verificeret = false,
                    Fristtype = Fristtype.Relativ,
                    Haendelse = "ved hændelsen"
                }
            ]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var frister = (await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>())!.Frister!;

        Assert.True(frister.Single(frist => frist.Citat == "verificeret citat").Verificeret);
        Assert.False(frister.Single(frist => frist.Citat == "ikke verificeret citat").Verificeret);
    }

    [Fact]
    public async Task US_5_1_Kriterie4_AnalyseApiReturnererVerificeringsstatusForOekonomiskeForhold()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "oekonomi-verifikation@example.com");
        var dokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til analyse.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            oekonomiskeForhold:
            [
                new OekonomiskForhold
                {
                    Beskrivelse = "Verificeret",
                    Citat = "verificeret økonomicitat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Forklaring = "Forklaring 1"
                },
                new OekonomiskForhold
                {
                    Beskrivelse = "Ikke verificeret",
                    Citat = "ikke verificeret økonomicitat",
                    Sidenummer = 1,
                    Verificeret = false,
                    Forklaring = "Forklaring 2"
                }
            ]);

        using var response = await HentFundAsync(client, dokumentId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var forhold = (await response.Content.ReadFromJsonAsync<HentAnalyseFundResponse>())!
            .OekonomiskeForhold!;

        Assert.True(forhold.Single(item => item.Citat == "verificeret økonomicitat").Verificeret);
        Assert.False(forhold.Single(item => item.Citat == "ikke verificeret økonomicitat").Verificeret);
    }

    [Fact]
    public async Task US_2_5_Kriterie9_BekraeftelseSletterKunGammelAnalysesFund()
    {
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "genanalyse-fund@example.com");
        var gammeltDokumentId = await UploadDokumentAsync(
            client,
            "Dette dokument indeholder tekst til genanalyse.");
        var andetDokumentId = await UploadDokumentAsync(
            client,
            "Dette andet dokument indeholder tekst til analyse.");
        var gammelAnalyseId = Guid.NewGuid();
        var andenAnalyseId = Guid.NewGuid();

        await TilfoejAnalyseAsync(
            factory,
            gammeltDokumentId,
            AnalyseStatus.Faerdig,
            gammelAnalyseId,
            [new Frist
            {
                Beskrivelse = "Gammelt fund",
                Citat = "gammelt citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);
        await TilfoejAnalyseAsync(
            factory,
            andetDokumentId,
            AnalyseStatus.Faerdig,
            andenAnalyseId,
            [new Frist
            {
                Beskrivelse = "Andet fund",
                Citat = "andet citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
            Assert.Equal(1, await context.Fund.CountAsync(fund => fund.AnalyseId == gammelAnalyseId));
        }

        using var startResponse = await client.PostAsync(
            $"/api/dokumenter/{gammeltDokumentId}/analyse",
            content: null);
        Assert.Equal(HttpStatusCode.Accepted, startResponse.StatusCode);
        var start = await startResponse.Content.ReadFromJsonAsync<StartAnalyseResponse>();
        analysator.AngivResultatFor(
            start!.AnalyseId,
            new DokumentAnalyseResultat(
                [new(
                    "Nyt fund",
                    "Dette dokument indeholder tekst til genanalyse.",
                    1,
                    Fristtype.Absolut,
                    null,
                    null,
                    null)],
                []));
        analysator.Frigiv();
        await VentPaaAnalyseStatusAsync(client, gammeltDokumentId, AnalyseStatus.Faerdig);

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var analyser = await verifyContext.Analyser
            .Where(analyse => analyse.DokumentId == gammeltDokumentId)
            .Include(analyse => analyse.Fund)
            .ToListAsync();
        var nyAnalyse = Assert.Single(analyser);
        Assert.Empty(await verifyContext.Fund.Where(fund => fund.AnalyseId == gammelAnalyseId).ToListAsync());
        Assert.Single(nyAnalyse.Fund);
        Assert.Equal(
            1,
            await verifyContext.Fund.CountAsync(fund => fund.AnalyseId == andenAnalyseId));
    }

    [Fact]
    public async Task AnalyseApi_FundKraeverEjerensByggeprojekt()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var anonymKlient = factory.CreateClient();
        using var ejerKlient = await OpretIndloggetKlientAsync(factory, "fund-owner@example.com");
        using var andenKlient = await OpretIndloggetKlientAsync(factory, "fund-other@example.com");
        var dokumentId = await UploadDokumentAsync(
            ejerKlient,
            "Dette dokument indeholder tekst til analyse.");

        using var anonymResponse = await anonymKlient.GetAsync(
            $"/api/dokumenter/{dokumentId}/analyse/fund");
        using var andenResponse = await andenKlient.GetAsync(
            $"/api/dokumenter/{dokumentId}/analyse/fund");
        using var ukendtResponse = await ejerKlient.GetAsync(
            $"/api/dokumenter/{Guid.NewGuid()}/analyse/fund");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, andenResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ukendtResponse.StatusCode);
    }

    private static async Task<Guid> UploadDokumentAsync(
        HttpClient client,
        string tekst,
        int antalSider = 1)
    {
        using var formular = new MultipartFormDataContent();
        var filindhold = new ByteArrayContent(OpretPdf(tekst, antalSider));
        filindhold.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        formular.Add(filindhold, "fil", "analyse.pdf");
        using var response = await client.PostAsync("/api/dokumenter", formular);
        var upload = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Analysegrundlag.Analyserbar, upload!.Dokument.Analysegrundlag);
        return upload.Dokument.Id;
    }

    private static async Task TilfoejAnalyseAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid dokumentId,
        AnalyseStatus status,
        Guid? analyseId = null,
        IReadOnlyList<Fund>? fund = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var dokument = await context.Dokumenter.SingleAsync(item => item.Id == dokumentId);
        context.Analyser.Add(new Analyse
        {
            Id = analyseId ?? Guid.NewGuid(),
            DokumentId = dokument.Id,
            Oprettet = DateTimeOffset.UtcNow,
            Status = status,
            Fund = fund?.ToList() ?? []
        });
        await context.SaveChangesAsync();
    }

    private static async Task TilfoejFaerdigAnalyseAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid dokumentId,
        IReadOnlyList<Frist>? frister = null,
        IReadOnlyList<OekonomiskForhold>? oekonomiskeForhold = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var dokument = await context.Dokumenter
            .Include(item => item.Sider)
            .SingleAsync(item => item.Id == dokumentId);
        var side = dokument.Sider.Single(item => item.Sidenummer == 1);
        foreach (var fund in frister ?? [])
        {
            fund.Id = Guid.NewGuid();
            fund.Side = fund.Sidenummer == 1 ? side : null;
        }
        foreach (var fund in oekonomiskeForhold ?? [])
        {
            fund.Id = Guid.NewGuid();
            fund.Side = fund.Sidenummer == 1 ? side : null;
        }

        context.Analyser.Add(new Analyse
        {
            Id = Guid.NewGuid(),
            DokumentId = dokument.Id,
            Oprettet = DateTimeOffset.UtcNow,
            Status = AnalyseStatus.Faerdig,
            Fund = [.. (frister ?? []), .. (oekonomiskeForhold ?? [])]
        });
        await context.SaveChangesAsync();
    }

    private static async Task<HttpResponseMessage> HentFundAsync(
        HttpClient client,
        Guid dokumentId) =>
        await client.GetAsync($"/api/dokumenter/{dokumentId}/analyse/fund");

    private static async Task VentPaaAnalyseStatusAsync(
        HttpClient client,
        Guid dokumentId,
        AnalyseStatus forventet)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(20));
        do
        {
            using var response = await client.GetAsync(
                $"/api/dokumenter/{dokumentId}/analyse",
                timeout.Token);
            var status = await response.Content.ReadFromJsonAsync<HentAnalyseStatusResponse>(
                timeout.Token);
            if (status?.Status == forventet)
            {
                return;
            }
        }
        while (await timer.WaitForNextTickAsync(timeout.Token));

        throw new TimeoutException("Analysen nåede ikke den forventede status.");
    }

    private static async Task<HttpClient> OpretIndloggetKlientAsync(
        BrugerkontoWebApplicationFactory factory,
        string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        using var response = await client.PostAsJsonAsync(
            "/api/brugerkonto/opret",
            new OpretBrugerkontoRequest
            {
                Email = email,
                Adgangskode = "Sikker1!",
                GentagAdgangskode = "Sikker1!"
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }

    private static bool FundetEgenskab(JsonElement element, string navn)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, navn, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (FundetEgenskab(property.Value, navn))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Any(item => FundetEgenskab(item, navn));
        }

        return false;
    }

    private static byte[] OpretPdf(string tekst, int antalSider)
    {
        var pdfBygger = new PdfDocumentBuilder();
        var skrifttype = pdfBygger.AddStandard14Font(Standard14Font.Helvetica);
        for (var i = 0; i < antalSider; i++)
        {
            var side = pdfBygger.AddPage(PageSize.A4, true);
            side.AddText(tekst, 12, new PdfPoint(72, 720), skrifttype);
        }

        return pdfBygger.Build();
    }
}

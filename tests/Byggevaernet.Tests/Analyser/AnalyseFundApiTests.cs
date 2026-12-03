using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Byggevaernet.Api.Data;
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
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Tests.Dokumenter;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Shared.Analyser;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Tests.Analyser;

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

    [Fact]
    public async Task US_3_3_Kriterie1_NytNavnVisesIOverblikket()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-opdateret-dokumentnavn@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Oprindeligt.pdf",
            "Dokumenttekst til test af nyt navn i overblikket.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Betalingsfrist",
                Citat = "Betaling skal ske inden fristen.",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);
        var opdateretNavn = "Beskrivende aftalenavn";

        using var opdaterResponse = await client.PutAsJsonAsync(
            $"/api/dokumenter/{dokumentId}",
            new OpdaterDokumentRequest(opdateretNavn, DokumentKategori.Kontrakt));
        var opdaterResultat =
            await opdaterResponse.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        Assert.Equal(HttpStatusCode.OK, opdaterResponse.StatusCode);
        Assert.Equal(opdateretNavn, opdaterResultat!.Dokument.Navn);
        Assert.Equal(DokumentKategori.Kontrakt, opdaterResultat.Dokument.Kategori);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var dokument = await context.Dokumenter
            .AsNoTracking()
            .SingleAsync(item => item.Id == dokumentId);
        Assert.Equal(opdaterResultat.Dokument.Navn, dokument.Navn);
        Assert.Equal(opdaterResultat.Dokument.Kategori, dokument.Kategori);

        using var overblikResponse = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await overblikResponse.Content.ReadFromJsonAsync<HentOverblikResponse>();
        Assert.Equal(HttpStatusCode.OK, overblikResponse.StatusCode);
        var frist = Assert.Single(overblik!.Frister);
        Assert.Equal(opdateretNavn, frist.Dokumentnavn);
    }

    [Fact]
    public async Task US_11_2_Kriterie1_OverblikReturnererFristerOgOekonomiFraAlleFaerdigeDokumenter()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-alle-fund@example.com");
        var foersteDokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Foerste.pdf",
            "Dette er det første dokument til analyse.");
        var andetDokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Andet.pdf",
            "Dette er det andet dokument til analyse.");

        await TilfoejFaerdigAnalyseAsync(
            factory,
            foersteDokumentId,
            [new Frist
            {
                Beskrivelse = "Første frist",
                Citat = "Første citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }],
            [new OekonomiskForhold
            {
                Beskrivelse = "Første økonomi",
                Citat = "Første økonomicitat",
                Sidenummer = 1,
                Verificeret = true,
                Forklaring = "Første forklaring"
            }]);
        await TilfoejFaerdigAnalyseAsync(
            factory,
            andetDokumentId,
            [new Frist
            {
                Beskrivelse = "Anden frist",
                Citat = "Andet citat",
                Sidenummer = 1,
                Verificeret = false,
                Fristtype = Fristtype.Relativ,
                Haendelse = "ved aflevering"
            }],
            [new OekonomiskForhold
            {
                Beskrivelse = "Anden økonomi",
                Citat = "Andet økonomicitat",
                Sidenummer = 1,
                Verificeret = false,
                Forklaring = "Anden forklaring"
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(2, overblik!.AntalFaerdigeAnalyser);
        Assert.Equal(2, overblik.Frister.Count);
        Assert.Equal(2, overblik.OekonomiskeForhold.Count);
        Assert.Equal(
            ["Andet.pdf", "Foerste.pdf"],
            overblik.Frister.Select(item => item.Dokumentnavn));
        Assert.Equal(
            ["Andet.pdf", "Foerste.pdf"],
            overblik.OekonomiskeForhold.Select(item => item.Dokumentnavn));
    }

    [Fact]
    public async Task US_11_2_Kriterie2_OverblikReturnererDokumentOgVerificeringForHvertFund()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-mapping@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Mapping.pdf",
            "Dette dokument bruges til mapping af alle felter.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Frist beskrivelse",
                Citat = "Frist citat",
                Sidenummer = 2,
                Verificeret = false,
                Fristtype = Fristtype.Relativ,
                Haendelse = "ved overtagelsen",
                Antal = 3,
                Enhed = Enhed.Uger
            }],
            [new OekonomiskForhold
            {
                Beskrivelse = "Økonomisk beskrivelse",
                Citat = "Økonomisk citat",
                Sidenummer = 1,
                Verificeret = true,
                Forklaring = "Økonomisk forklaring"
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();
        var frist = Assert.Single(overblik!.Frister);
        var forhold = Assert.Single(overblik.OekonomiskeForhold);

        Assert.Equal(dokumentId, frist.DokumentId);
        Assert.Equal("Mapping.pdf", frist.Dokumentnavn);
        Assert.Equal("Frist beskrivelse", frist.Frist.Beskrivelse);
        Assert.Equal("Frist citat", frist.Frist.Citat);
        Assert.Equal(2, frist.Frist.Sidenummer);
        Assert.False(frist.Frist.Verificeret);
        Assert.Equal(Fristtype.Relativ, frist.Frist.Fristtype);
        Assert.Equal("ved overtagelsen", frist.Frist.Haendelse);
        Assert.Equal(3, frist.Frist.Antal);
        Assert.Equal(Enhed.Uger, frist.Frist.Enhed);
        Assert.Equal(dokumentId, forhold.DokumentId);
        Assert.Equal("Mapping.pdf", forhold.Dokumentnavn);
        Assert.Equal("Økonomisk beskrivelse", forhold.Forhold.Beskrivelse);
        Assert.Equal("Økonomisk citat", forhold.Forhold.Citat);
        Assert.Equal(1, forhold.Forhold.Sidenummer);
        Assert.True(forhold.Forhold.Verificeret);
        Assert.Equal("Økonomisk forklaring", forhold.Forhold.Forklaring);
    }

    [Fact]
    public async Task Overblik_UdelukkerAndreBrugeresDokumenter()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var ejerKlient = await OpretIndloggetKlientAsync(
            factory,
            "overblik-ejer@example.com");
        using var andenKlient = await OpretIndloggetKlientAsync(
            factory,
            "overblik-anden@example.com");
        var ejerDokumentId = await UploadDokumentMedNavnAsync(
            ejerKlient,
            "Ejer.pdf",
            "Ejerens dokument til overblikket.");
        var andenDokumentId = await UploadDokumentMedNavnAsync(
            andenKlient,
            "Anden.pdf",
            "Den anden brugers dokument til overblikket.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            ejerDokumentId,
            [new Frist
            {
                Beskrivelse = "Ejerfund",
                Citat = "Ejerens citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);
        await TilfoejFaerdigAnalyseAsync(
            factory,
            andenDokumentId,
            [new Frist
            {
                Beskrivelse = "Andet fund",
                Citat = "Anden brugers citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await ejerKlient.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(1, overblik!.AntalFaerdigeAnalyser);
        var frist = Assert.Single(overblik.Frister);
        Assert.Equal(ejerDokumentId, frist.DokumentId);
        Assert.Equal("Ejer.pdf", frist.Dokumentnavn);
    }

    [Theory]
    [MemberData(nameof(AnalyseStatusserUdenFaerdigAnalyse))]
    public async Task Overblik_UdelukkerAnalyserDerIkkeErFaerdige(
        string scenarie,
        AnalyseStatus? status)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            $"overblik-status-{scenarie.GetHashCode()}@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Ikke-færdig.pdf",
            "Dette dokument har ikke en færdig analyse.");
        if (status is AnalyseStatus analyseStatus)
        {
            await TilfoejAnalyseAsync(factory, dokumentId, analyseStatus);
        }

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(0, overblik!.AntalFaerdigeAnalyser);
        Assert.Empty(overblik.Frister);
        Assert.Empty(overblik.OekonomiskeForhold);
    }

    [Fact]
    public async Task US_11_2_Kriterie4_IngenFaerdigeAnalyserGiverNulOgTommeLister()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-ingen-faerdige@example.com");

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(0, overblik!.AntalFaerdigeAnalyser);
        Assert.Empty(overblik.Frister);
        Assert.Empty(overblik.OekonomiskeForhold);
    }

    [Fact]
    public async Task US_11_2_Kriterie4_FaerdigAnalyseUdenFundTaellesMed()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-faerdig-uden-fund@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "TomAnalyse.pdf",
            "Dette dokument har en færdig analyse uden fund.");
        await TilfoejAnalyseAsync(factory, dokumentId, AnalyseStatus.Faerdig);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(1, overblik!.AntalFaerdigeAnalyser);
        Assert.Empty(overblik.Frister);
        Assert.Empty(overblik.OekonomiskeForhold);
    }

    [Fact]
    public async Task Overblik_SortererEfterDokumentnavnSideOgCitat()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-sortering@example.com");
        var dokumenter = new[]
        {
            ("Åbyhøj.pdf", "Aabyhoej dokument tekst til test"),
            ("Aftale.pdf", "Aftale dokument tekst til test"),
            ("Østergade.pdf", "Oester gade dokument tekst"),
            ("Zoneplan.pdf", "Zoneplan dokument tekst til test"),
            ("Ærø.pdf", "Aeroe dokument tekst til test")
        };
        var dokumentIder = new Dictionary<string, Guid>();
        foreach (var (navn, tekst) in dokumenter)
        {
            dokumentIder[navn] = await UploadDokumentMedNavnAsync(client, navn, tekst);
        }

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentIder["Åbyhøj.pdf"],
            [
                new Frist
                {
                    Beskrivelse = "Side 2",
                    Citat = "A-citat",
                    Sidenummer = 2,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Side 1 Z",
                    Citat = "Z-citat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Side 1 A",
                    Citat = "A-citat",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                }
            ]);
        foreach (var navn in new[] { "Aftale.pdf", "Zoneplan.pdf", "Ærø.pdf", "Østergade.pdf" })
        {
            await TilfoejFaerdigAnalyseAsync(
                factory,
                dokumentIder[navn],
                [new Frist
                {
                    Beskrivelse = navn,
                    Citat = navn,
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                }]);
        }

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(
            [
                "Aftale.pdf",
                "Zoneplan.pdf",
                "Ærø.pdf",
                "Østergade.pdf",
                "Åbyhøj.pdf",
                "Åbyhøj.pdf",
                "Åbyhøj.pdf"
            ],
            overblik!.Frister.Select(item => item.Dokumentnavn));
        Assert.Equal(
            ["A-citat", "Z-citat", "A-citat"],
            overblik.Frister
                .Where(item => item.Dokumentnavn == "Åbyhøj.pdf")
                .Select(item => item.Frist.Citat));
    }

    [Fact]
    public async Task US_4_2_Kriterie1_OverblikSortererFristerMedDatoEfterDatoDokumentnavnOgSide()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-dato-sortering@example.com");
        var dokumentIder = new Dictionary<string, Guid>
        {
            ["Zeta.pdf"] = await UploadDokumentMedNavnAsync(
                client,
                "Zeta.pdf",
                "Zeta dokumenttekst med mindst tyve tegn."),
            ["Alpha.pdf"] = await UploadDokumentMedNavnAsync(
                client,
                "Alpha.pdf",
                "Alpha dokumenttekst med mindst tyve tegn.")
        };

        await TilfoejFaerdigAnalyseAsync(
        factory,
        dokumentIder["Zeta.pdf"],
        [
              new Frist
                {
                    Beskrivelse = "Sen frist",
                    Citat = "20. januar 2027",
                    Sidenummer = 2,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Tidlig frist",
                    Citat = "16. januar 2027",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Samme dato side 1",
                    Citat = "20. januar 2027",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                }
            ]);
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentIder["Alpha.pdf"],
            [new Frist
            {
                Beskrivelse = "Samme dato",
                Citat = "20. januar 2027",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(
            ["Tidlig frist", "Samme dato", "Samme dato side 1", "Sen frist"],
            overblik!.Frister.Select(item => item.Frist.Beskrivelse));
        Assert.Equal(
            ["Zeta.pdf", "Alpha.pdf", "Zeta.pdf", "Zeta.pdf"],
            overblik.Frister.Select(item => item.Dokumentnavn));
        Assert.All(overblik.Frister, item => Assert.NotNull(item.Dato));
    }

    [Fact]
    public async Task Overblik_FristerUdenDatoKommerEfterFristerMedDato()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-uden-dato-sortering@example.com");
        var dokumentIder = new Dictionary<string, Guid>
        {
            ["B-Uden.pdf"] = await UploadDokumentMedNavnAsync(
                client,
                "B-Uden.pdf",
                "B dokumenttekst med mindst tyve tegn."),
            ["Z-Dato.pdf"] = await UploadDokumentMedNavnAsync(
                client,
                "Z-Dato.pdf",
                "Z dato dokumenttekst med tyve tegn."),
            ["A-Uden.pdf"] = await UploadDokumentMedNavnAsync(
                client,
                "A-Uden.pdf",
                "A dokumenttekst med mindst tyve tegn.")
        };

        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentIder["B-Uden.pdf"],
            [new Frist
            {
                Beskrivelse = "B uden dato",
                Citat = "Fristen afhænger af en hændelse",
                Sidenummer = 2,
                Verificeret = true,
                Fristtype = Fristtype.Relativ,
                Enhed = Enhed.Uger
            }]);
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentIder["Z-Dato.pdf"],
            [new Frist
            {
                Beskrivelse = "Med dato",
                Citat = "15. januar 2027",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentIder["A-Uden.pdf"],
            [new Frist
            {
                Beskrivelse = "A uden dato",
                Citat = "Ingen dato i dette citat",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(
            ["Z-Dato.pdf", "A-Uden.pdf", "B-Uden.pdf"],
            overblik!.Frister.Select(item => item.Dokumentnavn));
        Assert.NotNull(overblik.Frister[0].Dato);
        Assert.Null(overblik.Frister[1].Dato);
        Assert.Null(overblik.Frister[2].Dato);
    }

    [Fact]
    public async Task US_4_2_Kriterie2_OverblikReturnererFremhaevetForIDagOgIDagPlus14()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-fremhaevet@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Fremhaevet.pdf",
            "Fremhaevet dokumenttekst med tyve tegn.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [
                new Frist
                {
                    Beskrivelse = "I dag",
                    Citat = "15. januar 2027",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                },
                new Frist
                {
                    Beskrivelse = "Om fjorten dage",
                    Citat = "29. januar 2027",
                    Sidenummer = 1,
                    Verificeret = true,
                    Fristtype = Fristtype.Absolut
                }
            ]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(2, overblik!.Frister.Count);
        Assert.All(
            overblik.Frister,
            item => Assert.Equal(FristStatus.Fremhaevet, item.Status));
    }

    [Fact]
    public async Task US_4_2_Kriterie2_OverblikReturnererKommendeForIDagPlus15()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-kommende@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Kommende.pdf",
            "Kommende dokumenttekst med tyve tegn.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Om femten dage",
                Citat = "30. januar 2027",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(
            FristStatus.Kommende,
            Assert.Single(overblik!.Frister).Status);
    }

    [Fact]
    public async Task US_4_2_Kriterie3_OverblikReturnererOverskredetForDatoFoerIDag()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-overskredet@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "Overskredet.pdf",
            "Overskredet dokumenttekst med tyve tegn.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "I går",
                Citat = "14. januar 2027",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();

        Assert.Equal(
            FristStatus.Overskredet,
            Assert.Single(overblik!.Frister).Status);
    }

    [Fact]
    public async Task US_4_2_Kriterie4_OverblikReturnererAarsagForAbsolutFristUdenDato()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-absolut-uden-dato@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "AbsolutUdenDato.pdf",
            "Absolut uden dato dokumenttekst.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Uden dato",
                Citat = "Der er ingen genkendelig dato",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Absolut
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();
        var frist = Assert.Single(overblik!.Frister);

        Assert.Null(frist.Dato);
        Assert.Null(frist.Status);
        Assert.Equal(
            FristDatoAflaeser.DatoenKunneIkkeAflaeses,
            frist.Aarsag);
    }

    [Fact]
    public async Task US_4_2_Kriterie4_OverblikReturnererAarsagForRelativFrist()
    {
        await using var factory = new BrugerkontoWebApplicationFactory(
            tidsudbyder: new FastTidsudbyder(
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(
            factory,
            "overblik-relativ-uden-dato@example.com");
        var dokumentId = await UploadDokumentMedNavnAsync(
            client,
            "RelativUdenDato.pdf",
            "Relativ uden dato dokumenttekst.");
        await TilfoejFaerdigAnalyseAsync(
            factory,
            dokumentId,
            [new Frist
            {
                Beskrivelse = "Arbejdsdage",
                Citat = "Fem arbejdsdage efter hændelsen",
                Sidenummer = 1,
                Verificeret = true,
                Fristtype = Fristtype.Relativ,
                Enhed = Enhed.Arbejdsdage
            }]);

        using var response = await client.GetAsync("/api/dokumenter/overblik");
        var overblik = await response.Content.ReadFromJsonAsync<HentOverblikResponse>();
        var frist = Assert.Single(overblik!.Frister);

        Assert.Null(frist.Dato);
        Assert.Null(frist.Status);
        Assert.Equal(FristDatoAflaeser.RegnesIArbejdsdage, frist.Aarsag);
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

    private static async Task<Guid> UploadDokumentMedNavnAsync(
        HttpClient client,
        string filnavn,
        string tekst)
    {
        using var formular = new MultipartFormDataContent();
        var filindhold = new ByteArrayContent(OpretPdf(tekst, 1));
        filindhold.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        formular.Add(filindhold, "fil", filnavn);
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

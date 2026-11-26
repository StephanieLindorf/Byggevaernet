using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Brugerkonto;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Brugerkonto;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Byggevaernet.Tests.Dokumenter;

public class DokumentApiTests
{
    [Fact]
    public async Task US_2_1_Kriterie1_UploaderGyldigPdfOgLagrerFilOgSidetekst()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "upload@example.com");
        var pdf = OpretPdf("En kontrakt med udtrukket tekst.");

        using var response = await UploadAsync(
            client,
            pdf,
            "kontrakt.pdf",
            nameof(DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(DokumentKategori.Kontrakt, responseBody!.Dokument.Kategori);
        Assert.Equal("kontrakt.pdf", responseBody.Dokument.Navn);
        Assert.Equal(pdf.Length, responseBody.Dokument.Filstoerrelse);
        Assert.Equal(1, responseBody.Dokument.AntalSider);
        Assert.Equal(Analysegrundlag.Analyserbar, responseBody.Dokument.Analysegrundlag);
        Assert.Equal($"/api/dokumenter/{responseBody.Dokument.Id}", response.Headers.Location!.ToString());

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var dokument = await context.Dokumenter
            .Include(dokument => dokument.DokumentFil)
            .Include(dokument => dokument.Sider)
            .SingleAsync();

        Assert.Equal(pdf, dokument.DokumentFil.Indhold);
        Assert.Contains("En kontrakt med udtrukket tekst", dokument.Sider.Single().Tekst);
    }

    [Fact]
    public async Task US_3_1_Kriterie1_GemmerValgtKategori()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "selected-category@example.com");

        using var response = await UploadAsync(
            client,
            OpretPdf("Et dokument med kategori."),
            kategori: nameof(DokumentKategori.FinansieringLaaneaftale));
        var responseBody = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(
            DokumentKategori.FinansieringLaaneaftale,
            responseBody!.Dokument.Kategori);
    }

    [Fact]
    public async Task US_3_1_Kriterie3_GemmerAndetNaarKategoriIkkeVaelges()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "default-category@example.com");

        using var response = await UploadAsync(client, OpretPdf("Et dokument uden kategori."));
        var responseBody = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(DokumentKategori.Andet, responseBody!.Dokument.Kategori);
    }

    [Fact]
    public async Task US_2_1_Kriterie2_AfviserFilDerIkkeErPdf()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "invalid-pdf@example.com");

        using var response = await UploadAsync(client, [1, 2, 3], "billede.jpg");
        var responseBody = await response.Content.ReadFromJsonAsync<DokumentFejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("gyldig PDF", responseBody!.Fejlbeskeder.Single());
    }

    [Fact]
    public async Task US_2_1_Kriterie3_AfviserFilOver20MB()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "large-pdf@example.com");

        var forStorFil = new byte[20_971_521];
        using var response = await UploadAsync(client, forStorFil);
        var responseBody = await response.Content.ReadFromJsonAsync<DokumentFejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("20 MB", responseBody!.Fejlbeskeder.Single());

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        Assert.Empty(await context.Dokumenter.ToListAsync());
    }

    [Fact]
    public async Task US_2_1_Kriterie4_GemmerDokumentOver15SiderSomForLang()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "long-pdf@example.com");

        using var response = await UploadAsync(client, OpretPdf(new string('A', 20), 16));
        var responseBody = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(16, responseBody!.Dokument.AntalSider);
        Assert.Equal(Analysegrundlag.ForLang, responseBody.Dokument.Analysegrundlag);

        using var listeResponse = await client.GetAsync("/api/dokumenter");
        var liste = await listeResponse.Content.ReadFromJsonAsync<HentDokumentlisteResponse>();
        Assert.Contains(liste!.Dokumenter, dokument => dokument.Id == responseBody.Dokument.Id);
    }

    [Fact]
    public async Task ADR_0002_GemmerScannetDokument()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "scanned-pdf@example.com");

        using var response = await UploadAsync(client, OpretPdf("", 1));
        var responseBody = await response.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Analysegrundlag.Scannet, responseBody!.Dokument.Analysegrundlag);
    }

    [Fact]
    public async Task US_2_2_Kriterie1_ViserBrugerensDokumenterUdenFilindhold()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "list@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til listen."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var response = await client.GetAsync("/api/dokumenter");
        var responseBody = await response.Content.ReadFromJsonAsync<HentDokumentlisteResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dokument = Assert.Single(responseBody!.Dokumenter);
        Assert.Equal(uploaded!.Dokument.Id, dokument.Id);
        Assert.Equal("dokument.pdf", dokument.Navn);
    }

    [Fact]
    public async Task US_2_2_Kriterie2_ViserTomListeUdenDokumenter()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "empty-list@example.com");

        using var response = await client.GetAsync("/api/dokumenter");
        var responseBody = await response.Content.ReadFromJsonAsync<HentDokumentlisteResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(responseBody!.Dokumenter);
    }

    [Fact]
    public async Task US_2_4_Kriterie1_HenterDokumentdetaljer()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "details@example.com");
        var pdf = OpretPdf("Dokument med detaljer.");
        using var uploadResponse = await UploadAsync(
            client,
            pdf,
            "detaljer.pdf",
            nameof(DokumentKategori.Tidsplan));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var response = await client.GetAsync($"/api/dokumenter/{uploaded!.Dokument.Id}");
        var responseBody = await response.Content.ReadFromJsonAsync<HentDokumentDetaljerResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(uploaded.Dokument.Id, responseBody!.Dokument.Id);
        Assert.Equal("detaljer.pdf", responseBody.Dokument.Navn);
        Assert.Equal(DokumentKategori.Tidsplan, responseBody.Dokument.Kategori);
        Assert.Equal(pdf.Length, responseBody.Dokument.Filstoerrelse);
        Assert.NotEqual(default, responseBody.Dokument.Uploadet);
    }

    [Fact]
    public async Task US_2_3_Kriterie1_SletterDokumentOgTilknyttetIndhold()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "delete@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument der slettes."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var response = await client.DeleteAsync($"/api/dokumenter/{uploaded!.Dokument.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        Assert.Empty(await context.Dokumenter.ToListAsync());
        Assert.Empty(await context.DokumentFiler.ToListAsync());
        Assert.Empty(await context.Sider.ToListAsync());
    }

    [Fact]
    public async Task Dokumenter_AndenBrugerKanIkkeHenteEllerSletteDokument()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var ejerKlient = await OpretIndloggetKlientAsync(factory, "owner@example.com");
        using var andenBrugerKlient = await OpretIndloggetKlientAsync(factory, "other@example.com");
        using var uploadResponse = await UploadAsync(ejerKlient, OpretPdf("Privat dokument."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var dokumentUrl = $"/api/dokumenter/{uploaded!.Dokument.Id}";

        using var henteResponse = await andenBrugerKlient.GetAsync(dokumentUrl);
        using var sletteResponse = await andenBrugerKlient.DeleteAsync(dokumentUrl);
        using var ejerResponse = await ejerKlient.GetAsync(dokumentUrl);
        using var listeResponse = await andenBrugerKlient.GetAsync("/api/dokumenter");
        var liste = await listeResponse.Content.ReadFromJsonAsync<HentDokumentlisteResponse>();

        Assert.Equal(HttpStatusCode.NotFound, henteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, sletteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ejerResponse.StatusCode);
        Assert.Empty(liste!.Dokumenter);

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        Assert.Single(await context.Dokumenter.ToListAsync());
        Assert.Single(await context.DokumentFiler.ToListAsync());
        Assert.Single(await context.Sider.ToListAsync());
    }

    [Fact]
    public async Task OpdaterDokument_GemmerNavnOgKategoriSamlet()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-atomic@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til opdatering."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretNavn = "Underskrevet aftale";
        var opdateretKategori = DokumentKategori.Kontrakt;

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(opdateretNavn, opdateretKategori));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventet = uploaded.Dokument with
        {
            Navn = opdateretNavn,
            Kategori = opdateretKategori
        };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, responseBody!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task US_3_1_Kriterie2_KategoriKanAendres()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-category@example.com");
        using var uploadResponse = await UploadAsync(
            client,
            OpretPdf("Dokument til kategoriskift."),
            "uændret-navn.pdf",
            nameof(DokumentKategori.Tilbud));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretKategori = DokumentKategori.Kontrakt;

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(
                uploaded.Dokument.Navn,
                opdateretKategori));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventet = uploaded.Dokument with { Kategori = opdateretKategori };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, responseBody!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task OpdaterDokument_FjernerMellemrumOmkringNavnet()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-trim@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til trimning."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretNavn = "Nyt visningsnavn";

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest($"  {opdateretNavn}  ", DokumentKategori.Andet));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventet = uploaded.Dokument with { Navn = opdateretNavn };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, responseBody!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task OpdaterDokument_VirkerGennemRefitKlienten()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var klient = await OpretIndloggetKlientAsync(
            factory,
            "update-refit@example.com");
        using var uploadResponse = await UploadAsync(
            klient,
            OpretPdf("Dokument til Refit-opdatering."));
        var uploaded = await uploadResponse.Content
            .ReadFromJsonAsync<UploadDokumentResponse>();
        var dokumentApi = Refit.RestService
            .ForGenerated<Byggevaernet.Client.Api.IDokumentApi>(
                klient,
                Byggevaernet.Client.Api.RefitIndstillinger.Opret());

        using var response = await dokumentApi.OpdaterAsync(
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(
                "Tilbud badeværelse",
                DokumentKategori.Kontrakt));
        var forventet = uploaded.Dokument with
        {
            Navn = "Tilbud badeværelse",
            Kategori = DokumentKategori.Kontrakt
        };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, response.Content!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task US_3_3_Kriterie2_TomtNavnAfvises(string? navn)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-empty-name@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til validering."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(navn, DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<DokumentFejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Navnet må ikke være tomt."], responseBody!.Fejlbeskeder);
        Assert.Equal(
            uploaded.Dokument,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task OpdaterDokument_Accepterer255TegnEfterTrimning()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-255-name@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til længdegrænse."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretNavn = new string('A', DokumentKonstanter.MaksimalNavnlaengde);

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest($" {opdateretNavn} ", DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventet = uploaded.Dokument with
        {
            Navn = opdateretNavn,
            Kategori = DokumentKategori.Kontrakt
        };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, responseBody!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task OpdaterDokument_AfviserNavnOver255Tegn()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-256-name@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til længdegrænse."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretNavn = new string('A', 256);

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(opdateretNavn, DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<DokumentFejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Navnet må højst være 255 tegn."], responseBody!.Fejlbeskeder);
        Assert.Equal(
            uploaded.Dokument,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Theory]
    [InlineData(99)]
    [InlineData(null)]
    public async Task OpdaterDokument_AfviserUgyldigKategori(int? kategori)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-invalid-category@example.com");
        using var uploadResponse = await UploadAsync(client, OpretPdf("Dokument til kategori."));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        DokumentKategori? opdateretKategori = kategori is int vaerdi
            ? (DokumentKategori)vaerdi
            : null;

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest("Gyldigt navn", opdateretKategori));
        var responseBody = await response.Content.ReadFromJsonAsync<DokumentFejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ["Den valgte dokumentkategori er ugyldig."],
            responseBody!.Fejlbeskeder);
        Assert.Equal(
            uploaded.Dokument,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));
    }

    [Fact]
    public async Task OpdaterDokument_TilladerEnsNavne()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-duplicate-name@example.com");
        using var foersteUploadResponse = await UploadAsync(
            client,
            OpretPdf("Første dokument."),
            "Foerste.pdf");
        using var andetUploadResponse = await UploadAsync(
            client,
            OpretPdf("Andet dokument."),
            "Andet.pdf");
        var foersteUpload =
            await foersteUploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var andetUpload =
            await andetUploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var response = await OpdaterDokumentAsync(
            client,
            andetUpload!.Dokument.Id,
            new OpdaterDokumentRequest(
                foersteUpload!.Dokument.Navn,
                DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventetAndetDokument = andetUpload.Dokument with
        {
            Navn = foersteUpload.Dokument.Navn,
            Kategori = DokumentKategori.Kontrakt
        };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventetAndetDokument, responseBody!.Dokument);
        Assert.Equal(
            foersteUpload.Dokument,
            await HentDokumentFraDatabasenAsync(factory, foersteUpload.Dokument.Id));
        Assert.Equal(
            forventetAndetDokument,
            await HentDokumentFraDatabasenAsync(factory, andetUpload.Dokument.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpdaterDokument_UkendtEllerAndenBrugersDokumentGiver404(
        bool erAndenBrugersDokument)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-404-user@example.com");
        using var ejerKlient = await OpretIndloggetKlientAsync(factory, "update-404-owner@example.com");
        using var ejerUploadResponse = await UploadAsync(
            ejerKlient,
            OpretPdf("Dokument ejet af en anden bruger."));
        var ejerUpload =
            await ejerUploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        using var brugerUploadResponse = await UploadAsync(
            client,
            OpretPdf("Dokument til kontrol af uændret database."));
        var brugerUpload =
            await brugerUploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var dokumentId = erAndenBrugersDokument ? ejerUpload!.Dokument.Id : Guid.NewGuid();

        using var response = await OpdaterDokumentAsync(
            client,
            dokumentId,
            new OpdaterDokumentRequest("Gyldigt navn", DokumentKategori.Kontrakt));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            ejerUpload!.Dokument,
            await HentDokumentFraDatabasenAsync(factory, ejerUpload.Dokument.Id));
        Assert.Equal(
            brugerUpload!.Dokument,
            await HentDokumentFraDatabasenAsync(factory, brugerUpload.Dokument.Id));
    }

    [Fact]
    public async Task US_3_3_Kriterie1_NytNavnVisesIDokumentlisteOgDetaljer()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "update-visible-name@example.com");
        using var uploadResponse = await UploadAsync(
            client,
            OpretPdf("Dokument til visning af nyt navn."),
            "Oprindeligt.pdf");
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var opdateretNavn = "Beskrivende dokumentnavn";

        using var response = await OpdaterDokumentAsync(
            client,
            uploaded!.Dokument.Id,
            new OpdaterDokumentRequest(opdateretNavn, DokumentKategori.Kontrakt));
        var responseBody = await response.Content.ReadFromJsonAsync<OpdaterDokumentResponse>();
        var forventet = uploaded.Dokument with
        {
            Navn = opdateretNavn,
            Kategori = DokumentKategori.Kontrakt
        };

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(forventet, responseBody!.Dokument);
        Assert.Equal(
            forventet,
            await HentDokumentFraDatabasenAsync(factory, uploaded.Dokument.Id));

        using var listeResponse = await client.GetAsync("/api/dokumenter");
        var liste = await listeResponse.Content.ReadFromJsonAsync<HentDokumentlisteResponse>();
        Assert.Equal(HttpStatusCode.OK, listeResponse.StatusCode);
        Assert.Equal(
            opdateretNavn,
            Assert.Single(liste!.Dokumenter, dokument => dokument.Id == uploaded.Dokument.Id).Navn);

        using var detaljerResponse = await client.GetAsync(
            $"/api/dokumenter/{uploaded.Dokument.Id}");
        var detaljer = await detaljerResponse.Content
            .ReadFromJsonAsync<HentDokumentDetaljerResponse>();
        Assert.Equal(HttpStatusCode.OK, detaljerResponse.StatusCode);
        Assert.Equal(opdateretNavn, detaljer!.Dokument.Navn);
    }

    private static Task<HttpResponseMessage> OpdaterDokumentAsync(
        HttpClient client,
        Guid dokumentId,
        OpdaterDokumentRequest request) =>
        client.PutAsJsonAsync($"/api/dokumenter/{dokumentId}", request);

    private static async Task<DokumentDto> HentDokumentFraDatabasenAsync(
        BrugerkontoWebApplicationFactory factory,
        Guid dokumentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        return await context.Dokumenter
            .AsNoTracking()
            .Where(dokument => dokument.Id == dokumentId)
            .Select(dokument => new DokumentDto(
                dokument.Id,
                dokument.Navn,
                dokument.Kategori,
                dokument.Filstoerrelse,
                dokument.Uploadet,
                dokument.AntalSider,
                dokument.Analysegrundlag))
            .SingleAsync();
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

    private static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        byte[] filbytes,
        string filnavn = "dokument.pdf",
        string? kategori = null)
    {
        using var formular = new MultipartFormDataContent();
        var filindhold = new ByteArrayContent(filbytes);
        filindhold.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        formular.Add(filindhold, "fil", filnavn);
        if (kategori is not null)
        {
            formular.Add(new StringContent(kategori), "kategori");
        }

        return await client.PostAsync("/api/dokumenter", formular);
    }

    private static byte[] OpretPdf(string tekst, int antalSider = 1)
    {
        var pdfBygger = new PdfDocumentBuilder();
        var skrifttype = pdfBygger.AddStandard14Font(Standard14Font.Helvetica);

        for (var i = 0; i < antalSider; i++)
        {
            var side = pdfBygger.AddPage(PageSize.A4, true);
            if (tekst.Length > 0)
            {
                side.AddText(tekst, 12, new PdfPoint(72, 720), skrifttype);
            }
        }

        return pdfBygger.Build();
    }
}

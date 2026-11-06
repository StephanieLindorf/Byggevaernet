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

using Byggevaernet.Api.Data;
using Byggevaernet.Shared;
using Byggevaernet.Shared.Brugerkonto;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Tests.Analyser;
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
using Byggevaernet.Api.Analyser;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Analyser;

public class AnalyseApiTests
{
    [Fact]
    public async Task US_2_5_Kriterie1_StartAnalyseReturnerer202MedAnalyseIdOgStatus()
    {
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "start-analysis@example.com");
        using var uploadResponse = await UploadAsync(
            client,
            OpretPdf("Dette dokument indeholder tekst til analyse."));
        var upload = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        Assert.Equal(Analysegrundlag.Analyserbar, upload!.Dokument.Analysegrundlag);
        var dokumentId = upload.Dokument.Id;

        using var tomStatusResponse = await client.GetAsync($"/api/dokumenter/{dokumentId}/analyse");
        var tomStatus = await tomStatusResponse.Content.ReadFromJsonAsync<HentAnalyseStatusResponse>();

        Assert.Equal(HttpStatusCode.OK, tomStatusResponse.StatusCode);
        Assert.Null(tomStatus!.Status);

        using var startResponse = await client.PostAsync(
            $"/api/dokumenter/{dokumentId}/analyse",
            content: null);
        var start = await startResponse.Content.ReadFromJsonAsync<StartAnalyseResponse>();

        Assert.Equal(HttpStatusCode.Accepted, startResponse.StatusCode);
        Assert.NotEqual(Guid.Empty, start!.AnalyseId);
        Assert.Equal($"/api/dokumenter/{dokumentId}/analyse", startResponse.Headers.Location!.ToString());

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(start.AnalyseId, timeout.Token);
        using var statusResponse = await client.GetAsync($"/api/dokumenter/{dokumentId}/analyse");
        var status = await statusResponse.Content.ReadFromJsonAsync<HentAnalyseStatusResponse>();

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.Equal(AnalyseStatus.IGang, status!.Status);
    }

    [Fact]
    public async Task US_2_5_Kriterie7_AfviserAktivAnalyseOgBevarerDen()
    {
        var analysator = new FakeDokumentAnalysator { HoldesTilbage = true };
        await using var factory = new BrugerkontoWebApplicationFactory(analysator: analysator);
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "active-analysis@example.com");
        using var uploadResponse = await UploadAsync(
            client,
            OpretPdf("Dette dokument indeholder tekst til analyse."));
        var upload = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        Assert.Equal(Analysegrundlag.Analyserbar, upload!.Dokument.Analysegrundlag);
        var dokumentId = upload.Dokument.Id;

        using var firstResponse = await client.PostAsync(
            $"/api/dokumenter/{dokumentId}/analyse",
            content: null);
        var first = await firstResponse.Content.ReadFromJsonAsync<StartAnalyseResponse>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await analysator.VentPaaStartAsync(first!.AnalyseId, timeout.Token);

        using var secondResponse = await client.PostAsync(
            $"/api/dokumenter/{dokumentId}/analyse",
            content: null);
        var error = await secondResponse.Content.ReadFromJsonAsync<FejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);
        Assert.Equal(
            "Dokumentet har allerede en analyse, der afventer eller er i gang.",
            error!.Fejlbeskeder.Single());

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var existing = await context.Analyser.SingleAsync(analyse => analyse.DokumentId == dokumentId);
        Assert.Equal(first.AnalyseId, existing.Id);
        Assert.Equal(AnalyseStatus.IGang, existing.Status);
    }

    [Fact]
    public async Task US_2_5_Kriterie8_AfviserScannetOgForLangMedAarsag()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, "unanalysable@example.com");
        using var scannetResponse = await UploadAsync(client, OpretPdf(""));
        var scannet = await scannetResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        using var forLangResponse = await UploadAsync(client, OpretPdf(new string('A', 20), 16));
        var forLang = await forLangResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();

        using var scannetAnalyseResponse = await client.PostAsync(
            $"/api/dokumenter/{scannet!.Dokument.Id}/analyse",
            content: null);
        using var forLangAnalyseResponse = await client.PostAsync(
            $"/api/dokumenter/{forLang!.Dokument.Id}/analyse",
            content: null);
        var scannetFejl = await scannetAnalyseResponse.Content.ReadFromJsonAsync<FejlResponse>();
        var forLangFejl = await forLangAnalyseResponse.Content.ReadFromJsonAsync<FejlResponse>();

        Assert.Equal(HttpStatusCode.BadRequest, scannetAnalyseResponse.StatusCode);
        Assert.Equal(
            "Dokumentet kan ikke analyseres, fordi det er scannet.",
            scannetFejl!.Fejlbeskeder.Single());
        Assert.Equal(HttpStatusCode.BadRequest, forLangAnalyseResponse.StatusCode);
        Assert.Equal(
            "Dokumentet kan ikke analyseres, fordi det har mere end 15 sider.",
            forLangFejl!.Fejlbeskeder.Single());
    }

    [Fact]
    public async Task Analyse_AndenBrugerKanIkkeStarteEllerHenteAnalyse()
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var ejerKlient = await OpretIndloggetKlientAsync(factory, "analysis-owner@example.com");
        using var andenBrugerKlient = await OpretIndloggetKlientAsync(factory, "analysis-other@example.com");
        using var uploadResponse = await UploadAsync(ejerKlient, OpretPdf("Privat dokument."));
        var upload = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        var url = $"/api/dokumenter/{upload!.Dokument.Id}/analyse";

        using var startResponse = await andenBrugerKlient.PostAsync(url, content: null);
        using var statusResponse = await andenBrugerKlient.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, startResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, statusResponse.StatusCode);
    }

    [Fact]
    public async Task US_2_5_Kriterie9_ErstatterFaerdigAnalyse()
    {
        await ErstatAnalyseAsync(AnalyseStatus.Faerdig, "replace-finished@example.com");
    }

    [Fact]
    public async Task US_2_5_Kriterie3_ErstatterFejletAnalyseUdenBekraeftelse()
    {
        await ErstatAnalyseAsync(AnalyseStatus.Fejlet, "replace-failed@example.com");
    }

    private static async Task ErstatAnalyseAsync(AnalyseStatus status, string email)
    {
        await using var factory = new BrugerkontoWebApplicationFactory();
        await factory.EnsureDatabaseCreatedAsync();
        using var client = await OpretIndloggetKlientAsync(factory, email);
        using var uploadResponse = await UploadAsync(
            client,
            OpretPdf("Dette dokument indeholder tekst til en analyse."));
        var upload = await uploadResponse.Content.ReadFromJsonAsync<UploadDokumentResponse>();
        Assert.Equal(Analysegrundlag.Analyserbar, upload!.Dokument.Analysegrundlag);
        var dokumentId = upload.Dokument.Id;
        var gammelAnalyseId = Guid.NewGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
            context.Analyser.Add(new Analyse
            {
                Id = gammelAnalyseId,
                DokumentId = dokumentId,
                Oprettet = DateTimeOffset.UtcNow,
                Status = status,
                Fejlbesked = status == AnalyseStatus.Fejlet ? "Fejl." : null
            });
            await context.SaveChangesAsync();
        }

        using var response = await client.PostAsync(
            $"/api/dokumenter/{dokumentId}/analyse",
            content: null);
        var result = await response.Content.ReadFromJsonAsync<StartAnalyseResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(result);
        Assert.NotEqual(gammelAnalyseId, result.AnalyseId);

        await VentPaaAnalyseStatusAsync(client, dokumentId);
        await using var verifyScope = factory.Services.CreateAsyncScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();
        var analyses = await verifyContext.Analyser
            .Where(analyse => analyse.DokumentId == dokumentId)
            .ToListAsync();
        var replacement = Assert.Single(analyses);
        Assert.Equal(result.AnalyseId, replacement.Id);
    }

    private static async Task VentPaaAnalyseStatusAsync(HttpClient client, Guid dokumentId)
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
            if (status?.Status is AnalyseStatus.Faerdig or AnalyseStatus.Fejlet)
            {
                return;
            }
        }
        while (await timer.WaitForNextTickAsync(timeout.Token));

        throw new TimeoutException("Analysen nåede ikke en terminal status.");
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

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, byte[] filbytes)
    {
        using var formular = new MultipartFormDataContent();
        var filindhold = new ByteArrayContent(filbytes);
        filindhold.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        formular.Add(filindhold, "fil", "dokument.pdf");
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

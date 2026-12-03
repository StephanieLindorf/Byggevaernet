using Byggevaernet.Shared.Dokumenter;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Byggevaernet.Api.Dokumenter.Pdf;

namespace Byggevaernet.Tests.Dokumenter;

public class PdfDokumentBehandlerTests
{
    private readonly PdfDokumentBehandler behandler = new();

    [Fact]
    public void US_2_1_Kriterie4_DokumentMedMereEnd15SiderErForLang()
    {
        using var pdf = PdfTestHjaelper.OpretPdf(16, new string('A', 20));

        var resultat = behandler.Behandl(pdf);

        Assert.Equal(16, resultat.Sider.Count);
        Assert.Equal(16, resultat.Sider[^1].Sidenummer);
        Assert.Equal(Analysegrundlag.ForLang, resultat.Analysegrundlag);
    }

    [Fact]
    public void US_2_1_Kriterie4_DokumentMed15SiderErIkkeForLang()
    {
        using var pdf = PdfTestHjaelper.OpretPdf(15, new string('A', 20));

        var resultat = behandler.Behandl(pdf);

        Assert.Equal(15, resultat.Sider.Count);
        Assert.Equal(Analysegrundlag.Analyserbar, resultat.Analysegrundlag);
    }

    [Fact]
    public void PdfDokumentBehandler_PrioritererForLangOverScannet()
    {
        using var pdf = PdfTestHjaelper.OpretPdf(16, "A");

        var resultat = behandler.Behandl(pdf);

        Assert.Equal(Analysegrundlag.ForLang, resultat.Analysegrundlag);
    }

    [Theory]
    [InlineData(19, Analysegrundlag.Scannet)]
    [InlineData(20, Analysegrundlag.Analyserbar)]
    public void ADR_0002_KlassificererEfterGennemsnitligeIkkeBlanktegn(
        int tegnPrSide,
        Analysegrundlag forventetAnalysegrundlag)
    {
        using var pdf = PdfTestHjaelper.OpretPdf(1, new string('A', tegnPrSide));

        var resultat = behandler.Behandl(pdf);

        Assert.Equal(forventetAnalysegrundlag, resultat.Analysegrundlag);
    }

    [Fact]
    public void PdfDokumentBehandler_BevarerMellemrumMellemOrd()
    {
        using var pdf = PdfTestHjaelper.OpretPdf(1, "Hej verden");

        var resultat = behandler.Behandl(pdf);

        Assert.Contains("Hej verden", resultat.Sider[0].Tekst);
    }

    [Fact]
    public void PdfDokumentBehandler_AfviserIndholdDerIkkeErPdf()
    {
        using var pdf = new MemoryStream([1, 2, 3]);

        Assert.Throws<InvalidDataException>(() => behandler.Behandl(pdf));
    }

    [Fact]
    public void PdfDokumentBehandler_AfviserOedelaegtPdf()
    {
        var ugyldigtPdf = "%PDF-1.4\n" + new string('X', 500);
        using var pdf = new MemoryStream(System.Text.Encoding.ASCII.GetBytes(ugyldigtPdf));

        Assert.Throws<InvalidDataException>(() => behandler.Behandl(pdf));
    }

    private static class PdfTestHjaelper
    {
        public static MemoryStream OpretPdf(int antalSider, string tekstPrSide)
        {
            var pdfBygger = new PdfDocumentBuilder();
            var skrifttype = pdfBygger.AddStandard14Font(Standard14Font.Helvetica);

            for (var i = 0; i < antalSider; i++)
            {
                var side = pdfBygger.AddPage(PageSize.A4, true);
                side.AddText(tekstPrSide, 12, new PdfPoint(72, 720), skrifttype);
            }

            return new MemoryStream(pdfBygger.Build());
        }
    }
}

using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Dokumenter.Pdf;


namespace Byggevaernet.Tests.Analyser;

public class DokumentTekstByggerTests
{
    [Fact]
    public void ADR_0001_DokumenttekstByggerSamletTekstMedSidemarkorerISiderekkefolge()
    {
        var tekst = DokumentTekstBygger.Byg(
        [
            new UdtrukketSide(2, "Anden side"),
            new UdtrukketSide(1, "Første side")
        ]);

        Assert.Equal("[SIDE 1]\nFørste side\n[SIDE 2]\nAnden side", tekst);
    }
}

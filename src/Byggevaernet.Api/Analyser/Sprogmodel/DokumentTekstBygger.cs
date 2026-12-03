using Byggevaernet.Api.Dokumenter.Pdf;

namespace Byggevaernet.Api.Analyser.Sprogmodel;

public static class DokumentTekstBygger
{
    public static string Byg(IEnumerable<UdtrukketSide> sider) =>
        string.Join(
            "\n",
            sider.OrderBy(side => side.Sidenummer)
                .Select(side => $"[SIDE {side.Sidenummer}]\n{side.Tekst}"));
}

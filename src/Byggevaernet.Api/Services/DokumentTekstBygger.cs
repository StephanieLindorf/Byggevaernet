namespace Byggevaernet.Api.Services;

public static class DokumentTekstBygger
{
    public static string Byg(IEnumerable<UdtrukketSide> sider) =>
        string.Join(
            "\n",
            sider.OrderBy(side => side.Sidenummer)
                .Select(side => $"[SIDE {side.Sidenummer}]\n{side.Tekst}"));
}

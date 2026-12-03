using Byggevaernet.Client;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Client.Dokumenter;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Tests.Dokumenter;

public sealed class DokumentlisteOpdateringTests
{
    [Fact]
    public void DokumentlisteOpdatering_ErstatterDokumentPaaSammePlads()
    {
        var foerste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "Første",
            DokumentKategori.Tilbud);
        var midterste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000002"),
            "Midterste",
            DokumentKategori.Kontrakt);
        var sidste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000003"),
            "Sidste",
            DokumentKategori.Andet);
        var opdateret = Dokument(
            midterste.Id,
            "Midterste opdateret",
            DokumentKategori.Tegninger);

        var resultat = DokumentlisteOpdatering.Erstat(
            [foerste, midterste, sidste],
            opdateret);

        Assert.Equal(
            [foerste, opdateret, sidste],
            resultat);
    }

    [Fact]
    public void DokumentlisteOpdatering_BevarerListeVedUkendtId()
    {
        var foerste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "Første",
            DokumentKategori.Tilbud);
        var midterste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000002"),
            "Midterste",
            DokumentKategori.Kontrakt);
        var sidste = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000003"),
            "Sidste",
            DokumentKategori.Andet);
        var opdateret = Dokument(
            Guid.Parse("00000000-0000-0000-0000-000000000004"),
            "Ukendt",
            DokumentKategori.Tegninger);

        var resultat = DokumentlisteOpdatering.Erstat(
            [foerste, midterste, sidste],
            opdateret);

        Assert.Equal(
            [foerste, midterste, sidste],
            resultat);
    }

    private static DokumentDto Dokument(
        Guid id,
        string navn,
        DokumentKategori kategori) =>
        new(
            id,
            navn,
            kategori,
            1024,
            DateTimeOffset.Parse("2026-01-02T03:04:05+00:00"),
            1,
            Analysegrundlag.Analyserbar);
}

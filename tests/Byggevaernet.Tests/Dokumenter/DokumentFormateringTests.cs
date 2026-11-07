using Byggevaernet.Client;
using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Tests.Dokumenter;

public class DokumentFormateringTests
{
    [Fact]
    public void FormaterFilstoerrelse_Bruger1024SomGrundtal()
    {
        Assert.Equal("0 B", DokumentFormatering.FormaterFilstoerrelse(0));
        Assert.Equal("1023 B", DokumentFormatering.FormaterFilstoerrelse(1023));
        Assert.Equal("1 KB", DokumentFormatering.FormaterFilstoerrelse(1024));
        Assert.Equal("1,5 KB", DokumentFormatering.FormaterFilstoerrelse(1536));
        Assert.Equal("20 MB", DokumentFormatering.FormaterFilstoerrelse(20_971_520));
    }

    [Fact]
    public void FormaterDato_ViserDatoUdenKlokkeslaet()
    {
        var dato = new DateTimeOffset(2026, 11, 7, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("07-11-2026", DokumentFormatering.FormaterDato(dato));
    }

    [Fact]
    public void HentVisningsnavn_ViserAlleKategorierPaaDansk()
    {
        var visningsnavne = Enum.GetValues<DokumentKategori>()
            .Select(DokumentFormatering.HentVisningsnavn)
            .ToArray();

        Assert.Equal(
            [
                "Tilbud",
                "Kontrakt",
                "Tegninger",
                "Tidsplan",
                "Byggetilladelse",
                "Finansiering/Låneaftale",
                "Andet"
            ],
            visningsnavne);
    }
}

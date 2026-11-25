using Byggevaernet.Client;

namespace Byggevaernet.Tests.Dokumenter;

public sealed class OverblikFilterVisningTests
{
    [Fact]
    public void US_11_2_Kriterie1_StandardfilterAlleViserBeggeFundtyper()
    {
        var visning = new OverblikFilterVisning();

        Assert.True(visning.ViserFrister(OverblikFilter.Alle));
        Assert.True(visning.ViserOekonomiskeForhold(OverblikFilter.Alle));
    }

    [Fact]
    public void US_11_2_Kriterie3_FilterFristerViserKunFrister()
    {
        var visning = new OverblikFilterVisning();

        Assert.True(visning.ViserFrister(OverblikFilter.Frister));
        Assert.False(visning.ViserOekonomiskeForhold(OverblikFilter.Frister));
    }

    [Fact]
    public void US_11_2_Kriterie3_FilterOekonomiViserKunOekonomiskeForhold()
    {
        var visning = new OverblikFilterVisning();

        Assert.False(visning.ViserFrister(OverblikFilter.Oekonomi));
        Assert.True(visning.ViserOekonomiskeForhold(OverblikFilter.Oekonomi));
    }
}

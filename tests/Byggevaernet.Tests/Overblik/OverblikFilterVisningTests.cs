using Byggevaernet.Client;
using Byggevaernet.Client.Overblik;

namespace Byggevaernet.Tests.Overblik;

public sealed class OverblikFilterVisningTests
{
    [Fact]
    public void US_11_2_Kriterie1_StandardfilterAlleViserBeggeFundtyper()
    {
        Assert.True(OverblikFilterVisning.ViserFrister(OverblikFilter.Alle));
        Assert.True(OverblikFilterVisning.ViserOekonomiskeForhold(OverblikFilter.Alle));
    }

    [Fact]
    public void US_11_2_Kriterie3_FilterFristerViserKunFrister()
    {
        Assert.True(OverblikFilterVisning.ViserFrister(OverblikFilter.Frister));
        Assert.False(OverblikFilterVisning.ViserOekonomiskeForhold(OverblikFilter.Frister));
    }

    [Fact]
    public void US_11_2_Kriterie3_FilterOekonomiViserKunOekonomiskeForhold()
    {
        Assert.False(OverblikFilterVisning.ViserFrister(OverblikFilter.Oekonomi));
        Assert.True(OverblikFilterVisning.ViserOekonomiskeForhold(OverblikFilter.Oekonomi));
    }
}

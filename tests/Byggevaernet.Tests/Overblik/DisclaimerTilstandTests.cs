using Byggevaernet.Client;
using Byggevaernet.Client.Overblik;

namespace Byggevaernet.Tests.Overblik;

public class DisclaimerTilstandTests
{
    [Fact]
    public void US_11_1_Kriterie1_NyTilstandViserDisclaimer()
    {
        var tilstand = new DisclaimerTilstand();

        Assert.False(tilstand.ErLukket);
    }

    [Fact]
    public void DisclaimerTilstand_LukningHolderISammeInstans()
    {
        var tilstand = new DisclaimerTilstand();

        tilstand.Luk();

        Assert.True(tilstand.ErLukket);
    }

    [Fact]
    public void US_11_1_Kriterie2_NyTilstandViserDisclaimerIgen()
    {
        var lukketTilstand = new DisclaimerTilstand();
        lukketTilstand.Luk();

        var nyTilstand = new DisclaimerTilstand();

        Assert.False(nyTilstand.ErLukket);
    }
}

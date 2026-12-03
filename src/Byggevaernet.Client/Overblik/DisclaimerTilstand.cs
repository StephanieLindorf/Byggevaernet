namespace Byggevaernet.Client.Overblik;

public sealed class DisclaimerTilstand
{
    public bool ErLukket { get; private set; }

    public void Luk()
    {
        ErLukket = true;
    }
}

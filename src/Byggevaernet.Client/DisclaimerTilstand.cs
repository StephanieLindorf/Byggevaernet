namespace Byggevaernet.Client;

public sealed class DisclaimerTilstand
{
    public bool ErLukket { get; private set; }

    public void Luk()
    {
        ErLukket = true;
    }
}

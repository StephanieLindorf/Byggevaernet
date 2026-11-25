namespace Byggevaernet.Client;

public sealed class OverblikFilterVisning
{
    public bool ViserFrister(OverblikFilter filter) =>
        filter is OverblikFilter.Alle or OverblikFilter.Frister;

    public bool ViserOekonomiskeForhold(OverblikFilter filter) =>
        filter is OverblikFilter.Alle or OverblikFilter.Oekonomi;
}

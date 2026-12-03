namespace Byggevaernet.Client.Overblik;

public static class OverblikFilterVisning
{
    public static bool ViserFrister(OverblikFilter filter) =>
        filter is OverblikFilter.Alle or OverblikFilter.Frister;

    public static bool ViserOekonomiskeForhold(OverblikFilter filter) =>
        filter is OverblikFilter.Alle or OverblikFilter.Oekonomi;
}

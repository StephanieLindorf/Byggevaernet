namespace Byggevaernet.Api.Brugerkonto;

public sealed class OpretBrugerkontoResultat
{
    private OpretBrugerkontoResultat(Bruger? bruger, IReadOnlyList<string> fejlbeskeder)
    {
        Bruger = bruger;
        Fejlbeskeder = fejlbeskeder;
    }

    public Bruger? Bruger { get; }

    public IReadOnlyList<string> Fejlbeskeder { get; }

    public bool ErVellykket => Bruger is not null;

    public static OpretBrugerkontoResultat Vellykket(Bruger bruger) =>
        new(bruger, []);

    public static OpretBrugerkontoResultat Fejlet(IReadOnlyList<string> fejlbeskeder) =>
        new(null, fejlbeskeder);
}

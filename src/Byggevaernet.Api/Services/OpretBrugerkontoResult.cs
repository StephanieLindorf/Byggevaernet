using Byggevaernet.Api.Models;

namespace Byggevaernet.Api.Services;

public sealed class OpretBrugerkontoResult
{
    private OpretBrugerkontoResult(Bruger? bruger, IReadOnlyList<string> fejlbeskeder)
    {
        Bruger = bruger;
        Fejlbeskeder = fejlbeskeder;
    }

    public Bruger? Bruger { get; }

    public IReadOnlyList<string> Fejlbeskeder { get; }

    public bool ErVellykket => Bruger is not null;

    public static OpretBrugerkontoResult Vellykket(Bruger bruger) =>
        new(bruger, []);

    public static OpretBrugerkontoResult Fejlet(IReadOnlyList<string> fejlbeskeder) =>
        new(null, fejlbeskeder);
}

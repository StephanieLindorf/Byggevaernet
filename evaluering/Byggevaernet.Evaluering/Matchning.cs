using Byggevaernet.Api.Analyser.Efterbehandling;


namespace Byggevaernet.Evaluering;

public static class Matchning
{
    public static MatchningsResultat Match(
        IReadOnlyList<Modelfund> modelfund,
        IReadOnlyList<Facitfund> facitfund)
    {
        ArgumentNullException.ThrowIfNull(modelfund);
        ArgumentNullException.ThrowIfNull(facitfund);
        ValiderFacitId(facitfund);

        var muligePar = new List<MuligtPar>();

        for (var modelIndeks = 0; modelIndeks < modelfund.Count; modelIndeks++)
        {
            for (var facitIndeks = 0; facitIndeks < facitfund.Count; facitIndeks++)
            {
                var overlap = BeregnOverlap(modelfund[modelIndeks], facitfund[facitIndeks]);

                if (overlap > 0)
                {
                    muligePar.Add(new MuligtPar(modelIndeks, facitIndeks, overlap));
                }
            }
        }

        var brugteModelIndekser = new HashSet<int>();
        var brugteFacitIndekser = new HashSet<int>();
        var matchedePar = new List<MatchetFundpar>();

        foreach (var par in muligePar
                     .OrderByDescending(par => par.Overlap)
                     .ThenBy(par => facitfund[par.FacitIndeks].Id, StringComparer.Ordinal)
                     .ThenBy(par => par.ModelIndeks))
        {
            if (brugteModelIndekser.Contains(par.ModelIndeks)
                || brugteFacitIndekser.Contains(par.FacitIndeks))
            {
                continue;
            }

            brugteModelIndekser.Add(par.ModelIndeks);
            brugteFacitIndekser.Add(par.FacitIndeks);

            matchedePar.Add(new MatchetFundpar(
                par.ModelIndeks,
                facitfund[par.FacitIndeks],
                par.Overlap));
        }

        var umatchedeModelIndekser = Enumerable
            .Range(0, modelfund.Count)
            .Where(indeks => !brugteModelIndekser.Contains(indeks))
            .ToArray();

        var umatchedeFacitfund = Enumerable
            .Range(0, facitfund.Count)
            .Where(indeks => !brugteFacitIndekser.Contains(indeks))
            .Select(indeks => facitfund[indeks])
            .ToArray();

        return new MatchningsResultat(
            matchedePar,
            umatchedeModelIndekser,
            umatchedeFacitfund);
    }

    public static int BeregnCitatoverlap(string citatA, string citatB)
    {
        var ordA = OpdelIOrd(citatA);
        var ordB = OpdelIOrd(citatB);

        if (ordA.Length == 0 || ordB.Length == 0)
        {
            return 0;
        }

        var laengsteSekvens = 0;

        for (var startA = 0; startA < ordA.Length; startA++)
        {
            for (var startB = 0; startB < ordB.Length; startB++)
            {
                var sekvenslaengde = 0;

                while (startA + sekvenslaengde < ordA.Length
                    && startB + sekvenslaengde < ordB.Length
                    && ordA[startA + sekvenslaengde]
                        .Equals(ordB[startB + sekvenslaengde], StringComparison.Ordinal))
                {
                    sekvenslaengde++;
                }

                laengsteSekvens = Math.Max(laengsteSekvens, sekvenslaengde);
            }
        }

        return laengsteSekvens * 2 >= Math.Min(ordA.Length, ordB.Length)
            ? laengsteSekvens
            : 0;
    }

    private static void ValiderFacitId(IReadOnlyList<Facitfund> facitfund)
    {
        var facitIdSet = new HashSet<string>(StringComparer.Ordinal);

        foreach (var fund in facitfund)
        {
            if (!facitIdSet.Add(fund.Id))
            {
                throw new ArgumentException(
                    $"Facit-id'et '{fund.Id}' forekommer mere end én gang.",
                    nameof(facitfund));
            }
        }
    }

    private static int BeregnOverlap(Modelfund modelfund, Facitfund facitfund)
    {
        if (modelfund.Fundtype != facitfund.Fundtype)
        {
            return 0;
        }

        return BeregnCitatoverlap(modelfund.Citat, facitfund.Citat);
    }

    private static string[] OpdelIOrd(string citat) =>
        CitatNormalisering
            .Normaliser(citat)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private sealed record MuligtPar(
        int ModelIndeks,
        int FacitIndeks,
        int Overlap);
}

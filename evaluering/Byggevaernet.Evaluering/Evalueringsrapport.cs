namespace Byggevaernet.Evaluering;

public static class Evalueringsrapport
{
    public static EvalueringsrapportResultat Beregn(
        IReadOnlyList<EvalueringsDokumentResultat> resultater)
    {
        ArgumentNullException.ThrowIfNull(resultater);

        var dokumenter = resultater.Select(BeregnDokument).ToArray();
        var fundtypeMaalinger = Enum.GetValues<EvalueringsFundtype>()
            .Select(fundtype => BeregnFundtype(dokumenter, fundtype))
            .ToArray();

        return new(
            fundtypeMaalinger,
            BeregnKorrektSide(dokumenter),
            new(
                resultater.SelectMany(resultat => resultat.Modelfund)
                    .Count(fund => fund.Verificeret),
                resultater.Sum(resultat => resultat.Modelfund.Count)),
            BeregnKorrektFristtype(dokumenter),
            new(
                resultater.Count(resultat => resultat.Udfald == EvalueringsUdfald.Gyldigt),
                resultater.Count),
            Enum.GetValues<EvalueringsUdfald>()
                .Select(udfald => new EvalueringsUdfaldMaaling(
                    udfald,
                    resultater.Count(resultat => resultat.Udfald == udfald)))
                .ToArray(),
            dokumenter.Select(dokument => dokument.Maaling).ToArray(),
            dokumenter.SelectMany(dokument => dokument.OverseteFund).ToArray(),
            dokumenter.SelectMany(dokument => dokument.FalskeFund).ToArray());
    }

    private static DokumentBeregning BeregnDokument(
        EvalueringsDokumentResultat resultat)
    {
        var matchning = Matchning.Match(
            resultat.Modelfund.Select(fund => fund.TilMatchning()).ToArray(),
            resultat.Facitfund.Select(fund => fund.TilMatchning()).ToArray());

        var overseteFund = matchning.UmatchedeFacitfund
            .Select(fund => new EvalueringsOversetFund(
                resultat.Dokumentnavn,
                fund.Id,
                fund.Fundtype,
                resultat.Facitfund.First(facitfund => facitfund.Id == fund.Id).Side))
            .ToArray();
        var falskeFund = matchning.UmatchedeModelIndekser
            .Select(indeks => OpretFalskFund(resultat, indeks))
            .ToArray();

        return new(
            new EvalueringsDokumentMaaling(
                resultat.Dokumentnavn,
                resultat.Udfald,
                resultat.Svartid,
                resultat.Modelfund.Count,
                matchning.MatchedePar.Count,
                matchning.UmatchedeFacitfund.Count,
                matchning.UmatchedeModelIndekser.Count),
            resultat,
            matchning,
            overseteFund,
            falskeFund);
    }

    private static EvalueringsFalskFund OpretFalskFund(
        EvalueringsDokumentResultat resultat,
        int modelIndeks)
    {
        var modelfund = resultat.Modelfund[modelIndeks];
        var bedsteIkkeFund = resultat.IkkeFund
            .Select((ikkeFund, indeks) => new
            {
                IkkeFund = ikkeFund,
                Indeks = indeks,
                Overlap = Matchning.BeregnCitatoverlap(
                    modelfund.Citat,
                    ikkeFund.Citat)
            })
            .Where(kandidat => kandidat.Overlap > 0)
            .OrderByDescending(kandidat => kandidat.Overlap)
            .ThenBy(kandidat => kandidat.Indeks)
            .FirstOrDefault();

        return new(
            resultat.Dokumentnavn,
            modelfund.Fundtype,
            modelfund.Sidenummer,
            modelfund.Citat,
            modelfund.Verificeret,
            bedsteIkkeFund?.IkkeFund.Begrundelse);
    }

    private static EvalueringsFundtypeMaaling BeregnFundtype(
        IReadOnlyList<DokumentBeregning> dokumenter,
        EvalueringsFundtype fundtype)
    {
        var matchede = dokumenter
            .SelectMany(dokument => dokument.Matchning.MatchedePar)
            .Where(par => par.Facitfund.Fundtype == fundtype)
            .ToArray();
        var oversete = dokumenter
            .SelectMany(dokument => dokument.Matchning.UmatchedeFacitfund)
            .Count(fund => fund.Fundtype == fundtype);
        var falske = dokumenter
            .SelectMany(dokument => dokument.Matchning.UmatchedeModelIndekser
                .Select(indeks => dokument.Resultat.Modelfund[indeks]))
            .Count(fund => fund.Fundtype == fundtype);
        var fundne = matchede.Length;

        return new(
            fundtype,
            fundne,
            oversete,
            falske,
            new(fundne, fundne + falske),
            new(fundne, fundne + oversete));
    }

    private static EvalueringsAndel BeregnKorrektSide(
        IReadOnlyList<DokumentBeregning> dokumenter)
    {
        var matchede = dokumenter
            .SelectMany(dokument => dokument.Matchning.MatchedePar
                .Select(par => (
                    Model: dokument.Resultat.Modelfund[par.ModelIndeks],
                    Facit: dokument.Resultat.Facitfund.First(
                        fund => fund.Id == par.Facitfund.Id))))
            .ToArray();

        return new(
            matchede.Count(par => par.Model.Sidenummer == par.Facit.Side),
            matchede.Length);
    }

    private static EvalueringsAndel BeregnKorrektFristtype(
        IReadOnlyList<DokumentBeregning> dokumenter)
    {
        var fristpar = dokumenter
            .SelectMany(dokument => dokument.Matchning.MatchedePar
                .Where(par => par.Facitfund.Fundtype == EvalueringsFundtype.Frist)
                .Select(par => (
                    Model: dokument.Resultat.Modelfund[par.ModelIndeks],
                    Facit: dokument.Resultat.Facitfund.First(
                        fund => fund.Id == par.Facitfund.Id))))
            .ToArray();

        return new(
            fristpar.Count(par => par.Model.Fristtype == par.Facit.Fristtype),
            fristpar.Length);
    }

    private sealed record DokumentBeregning(
        EvalueringsDokumentMaaling Maaling,
        EvalueringsDokumentResultat Resultat,
        MatchningsResultat Matchning,
        IReadOnlyList<EvalueringsOversetFund> OverseteFund,
        IReadOnlyList<EvalueringsFalskFund> FalskeFund);
}

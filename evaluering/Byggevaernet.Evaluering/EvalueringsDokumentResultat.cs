namespace Byggevaernet.Evaluering;

public sealed record EvalueringsDokumentResultat(
    string Dokumentnavn,
    EvalueringsUdfald Udfald,
    TimeSpan Svartid,
    IReadOnlyList<EvalueringsModelfund> Modelfund,
    IReadOnlyList<EvalueringsFacitfund> Facitfund,
    IReadOnlyList<IkkeFund> IkkeFund);

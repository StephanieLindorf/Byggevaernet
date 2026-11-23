namespace Byggevaernet.Evaluering;

public sealed record MatchningsResultat(
    IReadOnlyList<MatchetFundpar> MatchedePar,
    IReadOnlyList<int> UmatchedeModelIndekser,
    IReadOnlyList<Facitfund> UmatchedeFacitfund);

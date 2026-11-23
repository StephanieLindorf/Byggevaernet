namespace Byggevaernet.Evaluering;

public sealed record MatchetFundpar(
    int ModelIndeks,
    Facitfund Facitfund,
    int Overlap);

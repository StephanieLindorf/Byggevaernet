namespace Byggevaernet.Evaluering;

public sealed record Facitfund(
    string Id,
    EvalueringsFundtype Fundtype,
    string Citat);

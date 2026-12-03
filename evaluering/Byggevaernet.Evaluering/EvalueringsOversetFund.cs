using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Evaluering;

public sealed record EvalueringsOversetFund(
    string Dokumentnavn,
    string FacitId,
    EvalueringsFundtype Fundtype,
    int Side);

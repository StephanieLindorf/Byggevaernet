using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Evaluering;

public sealed record EvalueringsFalskFund(
    string Dokumentnavn,
    EvalueringsFundtype Fundtype,
    int Side,
    string Citat,
    bool Verificeret,
    string? Begrundelse);

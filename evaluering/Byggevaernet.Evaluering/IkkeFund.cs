using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Evaluering;

public sealed record IkkeFund(
    int Side,
    string Citat,
    string Begrundelse);

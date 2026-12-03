using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Evaluering;

public sealed record EvalueringsFacitfund(
    string Id,
    EvalueringsFundtype Fundtype,
    int Side,
    string Citat,
    Fristtype? Fristtype,
    string? Haendelse,
    int? Antal,
    Enhed? Enhed)
{
    public Facitfund TilMatchning() => new(Id, Fundtype, Citat);
}

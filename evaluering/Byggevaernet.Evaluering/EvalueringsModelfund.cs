using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Evaluering;

public sealed record EvalueringsModelfund(
    EvalueringsFundtype Fundtype,
    string Citat,
    int Sidenummer,
    bool Verificeret,
    Fristtype? Fristtype)
{
    public Modelfund TilMatchning() => new(Fundtype, Citat);
}

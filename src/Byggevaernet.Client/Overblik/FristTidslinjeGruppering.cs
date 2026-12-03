using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Client.Overblik;

public static class FristTidslinjeGruppering
{
    public static FristTidslinjeGrupper Grupper(
        IReadOnlyList<OverblikFristDto> frister)
    {
        var overskredne = new List<OverblikFristDto>();
        var kommende = new List<OverblikFristDto>();
        var udenDato = new List<OverblikFristDto>();

        foreach (var frist in frister)
        {
            switch (frist.Status)
            {
                case FristStatus.Overskredet:
                    overskredne.Add(frist);
                    break;
                case FristStatus.Fremhaevet:
                case FristStatus.Kommende:
                    kommende.Add(frist);
                    break;
                case null:
                    udenDato.Add(frist);
                    break;
            }
        }

        return new FristTidslinjeGrupper(overskredne, kommende, udenDato);
    }
}

public sealed record FristTidslinjeGrupper(
    IReadOnlyList<OverblikFristDto> Overskredne,
    IReadOnlyList<OverblikFristDto> Kommende,
    IReadOnlyList<OverblikFristDto> UdenDato);

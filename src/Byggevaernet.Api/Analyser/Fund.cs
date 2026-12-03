using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Api.Analyser;

public abstract class Fund
{
    public Guid Id { get; set; }

    public Guid AnalyseId { get; set; }

    public string Beskrivelse { get; set; } = null!;

    public string Citat { get; set; } = null!;

    public int Sidenummer { get; set; }

    public Guid? SideId { get; set; }

    public bool Verificeret { get; set; }

    public Analyse Analyse { get; set; } = null!;

    public Side? Side { get; set; }
}

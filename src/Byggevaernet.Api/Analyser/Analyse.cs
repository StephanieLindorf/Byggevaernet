using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser;

public class Analyse
{
    public Guid Id { get; set; }

    public Guid DokumentId { get; set; }

    public DateTimeOffset Oprettet { get; set; }

    public AnalyseStatus Status { get; set; }

    public string? Fejlbesked { get; set; }

    public Dokument Dokument { get; set; } = null!;

    public ICollection<Fund> Fund { get; set; } = new List<Fund>();
}

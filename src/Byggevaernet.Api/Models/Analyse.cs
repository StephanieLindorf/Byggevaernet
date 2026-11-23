using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Models;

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

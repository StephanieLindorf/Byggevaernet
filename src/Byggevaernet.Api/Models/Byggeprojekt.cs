namespace Byggevaernet.Api.Models;

public class Byggeprojekt
{
    public Guid Id { get; set; }

    public DateTimeOffset Oprettet { get; set; }

    public string BrugerId { get; set; } = null!;

    public Bruger Bruger { get; set; } = null!;

    public ICollection<Dokument> Dokumenter { get; set; } = new List<Dokument>();
}

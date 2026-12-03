namespace Byggevaernet.Api.Dokumenter;

public class Side
{
    public Guid Id { get; set; }

    public Guid DokumentId { get; set; }

    public int Sidenummer { get; set; }

    public string Tekst { get; set; } = null!;

    public Dokument Dokument { get; set; } = null!;
}

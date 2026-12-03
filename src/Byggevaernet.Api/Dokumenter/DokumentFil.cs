namespace Byggevaernet.Api.Dokumenter;

public class DokumentFil
{
    public Guid DokumentId { get; set; }

    public byte[] Indhold { get; set; } = null!;

    public Dokument Dokument { get; set; } = null!;
}

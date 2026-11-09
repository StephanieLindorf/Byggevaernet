namespace Byggevaernet.Shared.Dokumenter;

public sealed record HentDokumentlisteResponse(IReadOnlyList<DokumentDto> Dokumenter);

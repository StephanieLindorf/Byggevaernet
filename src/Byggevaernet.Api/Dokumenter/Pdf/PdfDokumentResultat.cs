using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Dokumenter.Pdf;

public sealed record PdfDokumentResultat(
    IReadOnlyList<UdtrukketSide> Sider,
    Analysegrundlag Analysegrundlag);

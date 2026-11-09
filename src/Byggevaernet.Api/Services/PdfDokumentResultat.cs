using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Services;

public sealed record PdfDokumentResultat(
    IReadOnlyList<UdtrukketSide> Sider,
    Analysegrundlag Analysegrundlag);

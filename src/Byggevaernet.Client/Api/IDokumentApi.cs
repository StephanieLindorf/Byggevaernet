using Byggevaernet.Shared.Dokumenter;
using Refit;
using Byggevaernet.Shared.Analyser;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Client.Api;

public interface IDokumentApi
{
    [Multipart]
    [Post("/api/dokumenter")]
    Task<ApiResponse<UploadDokumentResponse>> UploadUdenKategoriAsync(
        [AliasAs("fil")] StreamPart fil);

    [Multipart]
    [Post("/api/dokumenter")]
    Task<ApiResponse<UploadDokumentResponse>> UploadMedKategoriAsync(
        [AliasAs("fil")] StreamPart fil,
        [AliasAs("kategori")] string kategori);

    [Get("/api/dokumenter")]
    Task<ApiResponse<HentDokumentlisteResponse>> HentListeAsync();

    [Get("/api/dokumenter/{id}")]
    Task<ApiResponse<HentDokumentDetaljerResponse>> HentDetaljerAsync(Guid id);

    [Put("/api/dokumenter/{id}")]
    Task<ApiResponse<OpdaterDokumentResponse>> OpdaterAsync(
        Guid id,
        [Body] OpdaterDokumentRequest request);

    [Post("/api/dokumenter/{id}/analyse")]
    Task<ApiResponse<StartAnalyseResponse>> StartAnalyseAsync(Guid id);

    [Get("/api/dokumenter/{id}/analyse")]
    Task<ApiResponse<HentAnalyseStatusResponse>> HentAnalyseStatusAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Get("/api/dokumenter/{id}/analyse/fund")]
    Task<ApiResponse<HentAnalyseFundResponse>> HentAnalyseFundAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Get("/api/dokumenter/overblik")]
    Task<ApiResponse<HentOverblikResponse>> HentOverblikAsync(
        CancellationToken cancellationToken = default);

    [Delete("/api/dokumenter/{id}")]
    Task<IApiResponse> SletAsync(Guid id);
}

using Byggevaernet.Shared.Brugerkonto;
using Refit;

namespace Byggevaernet.Client.Api;

public interface IBrugerkontoApi
{
    [Post("/api/brugerkonto/opret")]
    Task<ApiResponse<OpretBrugerkontoResponse>> OpretAsync(
        [Body] OpretBrugerkontoRequest request);

    [Post("/api/brugerkonto/login")]
    Task<ApiResponse<LogIndResponse>> LogIndAsync(
        [Body] LogIndRequest request);

    [Get("/api/brugerkonto/session")]
    Task<ApiResponse<BrugerSessionResponse>> HentSessionAsync();

    [Post("/api/brugerkonto/logout")]
    Task<IApiResponse> LogUdAsync();
}

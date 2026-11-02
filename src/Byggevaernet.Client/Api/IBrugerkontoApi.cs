using Byggevaernet.Shared.Brugerkonto;
using Refit;

namespace Byggevaernet.Client.Api;

public interface IBrugerkontoApi
{
    [Post("/api/brugerkonto/opret")]
    Task<ApiResponse<OpretBrugerkontoResponse>> OpretAsync(
        [Body] OpretBrugerkontoRequest request);
}

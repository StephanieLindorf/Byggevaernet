using System.Text.Json;
using Refit;

namespace Byggevaernet.Client.Api;

public static class RefitIndstillinger
{
    public static RefitSettings Opret() =>
        new()
        {
            ContentSerializer = new SystemTextJsonContentSerializer(
                new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };
}

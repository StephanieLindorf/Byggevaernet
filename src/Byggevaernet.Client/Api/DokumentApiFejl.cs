using System.Text.Json;
using Byggevaernet.Shared;
using Byggevaernet.Shared.Dokumenter;
using Refit;

namespace Byggevaernet.Client.Api;

public static class DokumentApiFejl
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<string> HentFejlbeskeder(
        ApiException? exception,
        string standardbesked)
    {
        if (string.IsNullOrWhiteSpace(exception?.Content))
        {
            return [standardbesked];
        }

        try
        {
            var fejlResponse = JsonSerializer.Deserialize<FejlResponse>(
                exception.Content,
                JsonOptions);
            var fejlbeskeder = fejlResponse?.Fejlbeskeder?
                .Where(fejlbesked => !string.IsNullOrWhiteSpace(fejlbesked))
                .ToArray();

            return fejlbeskeder is { Length: > 0 }
                ? fejlbeskeder
                : [standardbesked];
        }
        catch (JsonException)
        {
            return [standardbesked];
        }
    }
}

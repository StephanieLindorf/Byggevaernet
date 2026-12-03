using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser.Sprogmodel;

public sealed class OllamaDokumentAnalysator : IDokumentAnalysator
{
    private const string Konfigurationssektion = "Ollama";
    private const string SystempromptFil = "dokumentanalyse.systemprompt.txt";
    private const string SkemaFil = "dokumentanalyse.schema.json";
    private const double TegnPrToken = 2.5;
    private const int Protokoloverhead = 128;
    private const int OutputreservePrSide = 600;
    private const double Sikkerhedsmargin = 0.10;
    private static readonly Regex SidemarkoerRegex =
        new(@"^\[SIDE \d+\]$", RegexOptions.CultureInvariant | RegexOptions.Multiline | RegexOptions.Compiled);

    private readonly HttpClient httpClient;
    private readonly string adresse;
    private readonly string model;
    private readonly int kontekstvindue;
    private readonly double temperatur;
    private readonly bool think;
    private readonly TimeSpan timeout;
    private readonly string systemprompt;
    private readonly string skema;

    public OllamaDokumentAnalysator(HttpClient httpClient, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        adresse = configuration[$"{Konfigurationssektion}:Adresse"]
            ?? throw new InvalidOperationException("Indstillingen 'Ollama:Adresse' mangler.");
        model = configuration[$"{Konfigurationssektion}:Model"]
            ?? throw new InvalidOperationException("Indstillingen 'Ollama:Model' mangler.");
        kontekstvindue = configuration.GetValue<int?>(
            $"{Konfigurationssektion}:Kontekstvindue")
            ?? throw new InvalidOperationException("Indstillingen 'Ollama:Kontekstvindue' mangler.");
        temperatur = configuration.GetValue<double?>(
            $"{Konfigurationssektion}:Temperatur")
            ?? throw new InvalidOperationException("Indstillingen 'Ollama:Temperatur' mangler.");
        think = configuration.GetValue<bool?>(
            $"{Konfigurationssektion}:Think")
            ?? throw new InvalidOperationException("Indstillingen 'Ollama:Think' mangler.");
        var timeoutSekunder = configuration.GetValue<int?>(
            $"{Konfigurationssektion}:TimeoutSekunder") ?? 900;
        if (kontekstvindue < 1 || timeoutSekunder < 1)
        {
            throw new InvalidOperationException("Ollama-konfigurationen har ugyldige grænser.");
        }

        timeout = TimeSpan.FromSeconds(timeoutSekunder);
        this.httpClient.Timeout = timeout;
        systemprompt = LaesPromptfil(SystempromptFil);
        skema = LaesPromptfil(SkemaFil);
    }

    public async Task<DokumentAnalyseResultat> AnalyserAsync(
        string dokumenttekst,
        CancellationToken cancellationToken)
    {
        if (BeregnTokenestimat(systemprompt, dokumenttekst) > kontekstvindue)
        {
            throw new DokumentAnalyseKontekstOverskredetException();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(
            new Uri(adresse, UriKind.Absolute), "/api/chat"))
        {
            Content = JsonContent.Create(new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = systemprompt },
                    new { role = "user", content = dokumenttekst }
                },
                stream = false,
                format = JsonSerializer.Deserialize<JsonElement>(skema),
                options = new
                {
                    num_ctx = kontekstvindue,
                    temperature = temperatur
                },
                think
            })
        };

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutSource.Token);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DokumentAnalyseTimeoutException();
        }
        catch (HttpRequestException)
        {
            throw new DokumentAnalyseForbindelsesException();
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new DokumentAnalyseForbindelsesException();
            }

            string raaHttpSvar;
            try
            {
                raaHttpSvar = await response.Content.ReadAsStringAsync(timeoutSource.Token);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new DokumentAnalyseTimeoutException();
            }

            string raaModelsvar;
            try
            {
                using var ollamaSvar = JsonDocument.Parse(raaHttpSvar);
                var message = ollamaSvar.RootElement.GetProperty("message");
                raaModelsvar = message.GetProperty("content").GetString()
                    ?? throw new InvalidOperationException();
            }
            catch (JsonException)
            {
                throw new UgyldigtDokumentAnalyseSvarException(raaHttpSvar);
            }
            catch (InvalidOperationException)
            {
                throw new UgyldigtDokumentAnalyseSvarException(raaHttpSvar);
            }
            catch (KeyNotFoundException)
            {
                throw new UgyldigtDokumentAnalyseSvarException(raaHttpSvar);
            }

            return ParseSvar(raaModelsvar);
        }
    }

    public static int BeregnTokenestimat(string systemprompt, string dokumenttekst)
    {
        var sideantal = SidemarkoerRegex.Count(dokumenttekst);
        var tegnTokens = Math.Ceiling((systemprompt.Length + dokumenttekst.Length) / TegnPrToken);
        var grundestimat = tegnTokens + Protokoloverhead + (OutputreservePrSide * sideantal);
        return (int)Math.Ceiling(grundestimat * (1 + Sikkerhedsmargin));
    }

    private static DokumentAnalyseResultat ParseSvar(string raaModelsvar)
    {
        try
        {
            using var dokument = JsonDocument.Parse(raaModelsvar);
            var rod = dokument.RootElement;
            KraevObjekt(rod);
            KraevFelter(
                rod,
                ["deadlines", "oekonomi"],
                ["deadlines", "oekonomi"]);

            return new DokumentAnalyseResultat(
                ParseFrister(rod.GetProperty("deadlines")),
                ParseOekonomi(rod.GetProperty("oekonomi")))
            {
                RaaModelsvar = raaModelsvar
            };
        }
        catch (JsonException)
        {
            throw new UgyldigtDokumentAnalyseSvarException(raaModelsvar);
        }
        catch (FormatException)
        {
            throw new UgyldigtDokumentAnalyseSvarException(raaModelsvar);
        }
        catch (InvalidOperationException)
        {
            throw new UgyldigtDokumentAnalyseSvarException(raaModelsvar);
        }
    }

    private static List<FristAnalyseResultat> ParseFrister(JsonElement element)
    {
        KraevArray(element);
        var frister = new List<FristAnalyseResultat>();
        foreach (var item in element.EnumerateArray())
        {
            KraevObjekt(item);
            KraevFelter(
                item,
                ["beskrivelse", "fristtype", "side", "citat"],
                ["beskrivelse", "fristtype", "haendelse", "antal", "enhed", "side", "citat"]);
            var fristtype = ParseFristtype(item.GetProperty("fristtype"));
            var haendelse = OptionalString(item, "haendelse");
            var antal = OptionalInt(item, "antal");
            var enhed = ParseEnhed(item);

            if ((fristtype == Fristtype.Relativ && string.IsNullOrWhiteSpace(haendelse))
                || ((antal is null) != (enhed is null)))
            {
                throw new FormatException();
            }

            frister.Add(new FristAnalyseResultat(
                KraevString(item, "beskrivelse"),
                KraevString(item, "citat"),
                KraevPositivInt(item, "side"),
                fristtype,
                haendelse,
                antal,
                enhed));
        }

        return frister;
    }

    private static List<OekonomiskForholdAnalyseResultat> ParseOekonomi(JsonElement element)
    {
        KraevArray(element);
        var forhold = new List<OekonomiskForholdAnalyseResultat>();
        foreach (var item in element.EnumerateArray())
        {
            KraevObjekt(item);
            KraevFelter(
                item,
                ["beskrivelse", "forklaring", "side", "citat"],
                ["beskrivelse", "forklaring", "side", "citat"]);
            forhold.Add(new OekonomiskForholdAnalyseResultat(
                KraevString(item, "beskrivelse"),
                KraevString(item, "citat"),
                KraevPositivInt(item, "side"),
                KraevString(item, "forklaring")));
        }

        return forhold;
    }

    private static Fristtype ParseFristtype(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new FormatException();
        }

        return element.GetString() switch
        {
            "absolut" => Fristtype.Absolut,
            "relativ" => Fristtype.Relativ,
            _ => throw new FormatException()
        };
    }

    private static Enhed? ParseEnhed(JsonElement item)
    {
        if (!item.TryGetProperty("enhed", out var element))
        {
            return null;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            throw new FormatException();
        }

        return element.GetString() switch
        {
            "dage" => Enhed.Dage,
            "uger" => Enhed.Uger,
            "maaneder" => Enhed.Maaneder,
            "hverdage" => Enhed.Hverdage,
            "arbejdsdage" => Enhed.Arbejdsdage,
            _ => throw new FormatException()
        };
    }

    private static string? OptionalString(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : throw new FormatException();
    }

    private static int? OptionalInt(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out var value)
            && value >= 1
            ? value
            : throw new FormatException();
    }

    private static int KraevPositivInt(JsonElement item, string property) =>
        OptionalInt(item, property) ?? throw new FormatException();

    private static string KraevString(JsonElement item, string property) =>
        OptionalString(item, property) ?? throw new FormatException();

    private static void KraevObjekt(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException();
        }
    }

    private static void KraevArray(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException();
        }
    }

    private static void KraevFelter(
        JsonElement element,
        IReadOnlyCollection<string> required,
        IReadOnlyCollection<string> allowed)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new FormatException();
            }
        }

        foreach (var property in required)
        {
            if (!element.TryGetProperty(property, out _))
            {
                throw new FormatException();
            }
        }
    }

    private static string LaesPromptfil(string filnavn) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "prompts", filnavn))
            .ReplaceLineEndings("\n");
}

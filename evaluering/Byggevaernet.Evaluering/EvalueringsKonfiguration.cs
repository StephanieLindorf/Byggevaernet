using Microsoft.Extensions.Configuration;

namespace Byggevaernet.Evaluering;

public static class EvalueringsKonfiguration
{
    public static IConfiguration Indlaes(string mappe)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mappe);

        var appsettings = Path.Combine(mappe, "appsettings.json");
        if (!File.Exists(appsettings))
        {
            throw new EvalueringsInputException(
                $"Konfigurationsfilen '{appsettings}' findes ikke.");
        }

        var promptmappe = Path.Combine(mappe, "prompts");
        foreach (var promptfil in new[]
        {
            "dokumentanalyse.systemprompt.txt",
            "dokumentanalyse.schema.json"
        })
        {
            var sti = Path.Combine(promptmappe, promptfil);
            if (!File.Exists(sti))
            {
                throw new EvalueringsInputException(
                    $"Promptfilen '{sti}' findes ikke.");
            }
        }

        var konfiguration = new ConfigurationBuilder()
            .SetBasePath(mappe)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        if (konfiguration.GetSection("Ollama").Exists() is false)
        {
            throw new EvalueringsInputException(
                $"Konfigurationsfilen '{appsettings}' mangler sektionen 'Ollama'.");
        }

        return konfiguration;
    }
}

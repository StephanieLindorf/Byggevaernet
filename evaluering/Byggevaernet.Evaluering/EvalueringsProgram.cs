using System.Globalization;
using System.Text;
using Byggevaernet.Api.Analyser.Sprogmodel;

namespace Byggevaernet.Evaluering;

public static class EvalueringsProgram
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine(
                "Brug: Byggevaernet.Evaluering <dokumentmappe> <outputmappe>");
            return 1;
        }

        using var cancellationSource = new CancellationTokenSource();
        ConsoleCancelEventHandler annuller = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellationSource.Cancel();
        };
        Console.CancelKeyPress += annuller;

        try
        {
            var dokumentmappe = Path.GetFullPath(args[0]);
            var outputmappe = Path.GetFullPath(args[1]);
            var konfiguration = EvalueringsKonfiguration.Indlaes(AppContext.BaseDirectory);
            using var httpClient = new HttpClient();
            var analysator = new OllamaDokumentAnalysator(httpClient, konfiguration);
            var promptmappe = Path.Combine(AppContext.BaseDirectory, "prompts");
            var systemprompt = File.ReadAllText(
                Path.Combine(promptmappe, "dokumentanalyse.systemprompt.txt"));
            var skema = File.ReadAllText(
                Path.Combine(promptmappe, "dokumentanalyse.schema.json"));
            var overskrift = new EvalueringsrapportOverskrift(
                DateTimeOffset.Now,
                konfiguration["Ollama:Model"]
                    ?? throw new EvalueringsInputException(
                        "Konfigurationen mangler Ollama:Model."),
                int.Parse(
                    konfiguration["Ollama:Kontekstvindue"]
                        ?? throw new EvalueringsInputException(
                            "Konfigurationen mangler Ollama:Kontekstvindue."),
                    CultureInfo.InvariantCulture),
                decimal.Parse(
                    konfiguration["Ollama:Temperatur"]
                        ?? throw new EvalueringsInputException(
                            "Konfigurationen mangler Ollama:Temperatur."),
                    CultureInfo.InvariantCulture),
                bool.Parse(
                    konfiguration["Ollama:Think"]
                        ?? throw new EvalueringsInputException(
                            "Konfigurationen mangler Ollama:Think.")),
                PromptHash.BeregnPromptSha256(systemprompt),
                PromptHash.BeregnPromptSha256(skema));

            Console.WriteLine(
                $"Model: {konfiguration["Ollama:Model"]}, adresse: {konfiguration["Ollama:Adresse"]}");

            var koerer = new EvalueringsKoerer(
                analysator,
                dokumentmappe,
                outputmappe,
                Console.Out);

            var resultater = await koerer.KoerAsync(cancellationSource.Token);
            var rapport = EvalueringsrapportFormatter.Formater(
                Evalueringsrapport.Beregn(resultater),
                overskrift);
            var rapportsti = Path.Combine(outputmappe, "rapport.md");
            File.WriteAllText(rapportsti, rapport, new UTF8Encoding(false));
            Console.WriteLine($"Rapport: {rapportsti}");
            return 0;
        }
        catch (EvalueringsInputException exception)
        {
            Console.Error.WriteLine($"Evalueringsfejl: {exception.Message}");
            return 1;
        }
        catch (DokumentAnalyseForbindelsesException)
        {
            Console.Error.WriteLine(
                "Evalueringsfejl: Ollama kunne ikke kontaktes.");
            return 1;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Evalueringen blev annulleret.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= annuller;
        }
    }
}

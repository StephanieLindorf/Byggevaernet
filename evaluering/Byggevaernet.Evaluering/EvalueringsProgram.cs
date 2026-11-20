using Byggevaernet.Api.Services;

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

            Console.WriteLine(
                $"Model: {konfiguration["Ollama:Model"]}, adresse: {konfiguration["Ollama:Adresse"]}");

            var koerer = new EvalueringsKoerer(
                analysator,
                dokumentmappe,
                outputmappe,
                Console.Out);

            await koerer.KoerAsync(cancellationSource.Token);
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

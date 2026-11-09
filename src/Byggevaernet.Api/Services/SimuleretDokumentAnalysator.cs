namespace Byggevaernet.Api.Services;

public sealed class SimuleretDokumentAnalysator(IConfiguration configuration)
    : IDokumentAnalysator
{
    private readonly int ventetidSekunder =
        configuration.GetValue<int?>("Analyse:SimuleretVentetidSekunder")
        ?? throw new InvalidOperationException(
            "Indstillingen 'Analyse:SimuleretVentetidSekunder' mangler.");

    public Task AnalyserAsync(Guid analyseId, CancellationToken cancellationToken)
    {
        if (ventetidSekunder < 1)
        {
            throw new InvalidOperationException(
                "Indstillingen 'Analyse:SimuleretVentetidSekunder' skal være mindst 1.");
        }

        return Task.Delay(TimeSpan.FromSeconds(ventetidSekunder), cancellationToken);
    }
}

namespace Byggevaernet.Api.Services;

public sealed class SimuleretDokumentAnalysator(IConfiguration configuration)
    : IDokumentAnalysator
{
    private readonly int ventetidSekunder =
        configuration.GetValue<int?>("Analyse:SimuleretVentetidSekunder")
        ?? throw new InvalidOperationException(
            "Indstillingen 'Analyse:SimuleretVentetidSekunder' mangler.");

    public async Task<DokumentAnalyseResultat> AnalyserAsync(
        string dokumenttekst,
        CancellationToken cancellationToken)
    {
        if (ventetidSekunder < 1)
        {
            throw new InvalidOperationException(
                "Indstillingen 'Analyse:SimuleretVentetidSekunder' skal være mindst 1.");
        }

        await Task.Delay(TimeSpan.FromSeconds(ventetidSekunder), cancellationToken);
        return DokumentAnalyseResultat.Tomt;
    }
}

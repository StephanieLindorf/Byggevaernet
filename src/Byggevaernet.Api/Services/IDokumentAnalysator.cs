namespace Byggevaernet.Api.Services;

public interface IDokumentAnalysator
{
    Task<DokumentAnalyseResultat> AnalyserAsync(
        string dokumenttekst,
        CancellationToken cancellationToken);
}

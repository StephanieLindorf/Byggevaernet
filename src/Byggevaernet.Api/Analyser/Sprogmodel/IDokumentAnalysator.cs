namespace Byggevaernet.Api.Analyser.Sprogmodel;

public interface IDokumentAnalysator
{
    Task<DokumentAnalyseResultat> AnalyserAsync(
        string dokumenttekst,
        CancellationToken cancellationToken);
}

namespace Byggevaernet.Api.Services;

public interface IDokumentAnalysator
{
    Task AnalyserAsync(Guid analyseId, CancellationToken cancellationToken);
}

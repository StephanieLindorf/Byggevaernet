using System.Collections.Concurrent;
using Byggevaernet.Api.Services;

namespace Byggevaernet.Tests.Analyser;

internal sealed class FakeDokumentAnalysator : IDokumentAnalysator
{
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource> starter = new();
    private readonly ConcurrentDictionary<Guid, byte> fejledeAnalyser = new();
    private readonly ConcurrentQueue<Guid> startedeAnalyser = new();
    private readonly TaskCompletionSource frigivelse =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool HoldesTilbage { get; set; }

    public IReadOnlyCollection<Guid> StartedeAnalyser => startedeAnalyser.ToArray();

    public void FejlFor(Guid analyseId) => fejledeAnalyser.TryAdd(analyseId, 0);

    public void Frigiv() => frigivelse.TrySetResult();

    public Task VentPaaStartAsync(Guid analyseId, CancellationToken cancellationToken) =>
        starter.GetOrAdd(
            analyseId,
            _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
        .Task.WaitAsync(cancellationToken);

    public async Task AnalyserAsync(Guid analyseId, CancellationToken cancellationToken)
    {
        startedeAnalyser.Enqueue(analyseId);
        starter.GetOrAdd(
            analyseId,
            _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .TrySetResult();

        if (HoldesTilbage)
        {
            await frigivelse.Task.WaitAsync(cancellationToken);
        }

        if (fejledeAnalyser.ContainsKey(analyseId))
        {
            throw new InvalidOperationException("Denne fejltekst må ikke vises eller logges.");
        }
    }
}

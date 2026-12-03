using System.Threading.Channels;

namespace Byggevaernet.Api.Analyser.Koe;

public sealed class AnalyseKoe
{
    private readonly Channel<Guid> kanal = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public void LaegIKoe(Guid analyseId)
    {
        if (!kanal.Writer.TryWrite(analyseId))
        {
            throw new InvalidOperationException("Analysen kunne ikke lægges i køen.");
        }
    }

    public IAsyncEnumerable<Guid> LaesAlleAsync(CancellationToken cancellationToken) =>
        kanal.Reader.ReadAllAsync(cancellationToken);
}

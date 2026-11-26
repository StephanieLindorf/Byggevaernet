namespace Byggevaernet.Tests.Dokumenter;

internal sealed class FastTidsudbyder(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

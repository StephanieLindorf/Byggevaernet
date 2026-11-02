namespace Byggevaernet.Shared.Brugerkonto;

public sealed record OpretBrugerkontoResponse(
    bool ErOprettet,
    IReadOnlyList<string> Fejlbeskeder);

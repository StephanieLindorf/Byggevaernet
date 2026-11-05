namespace Byggevaernet.Shared.Brugerkonto;

public sealed record LogIndResponse(
    bool ErLoggetInd,
    IReadOnlyList<string> Fejlbeskeder);

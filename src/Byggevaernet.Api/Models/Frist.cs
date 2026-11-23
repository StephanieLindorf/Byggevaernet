using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Models;

public sealed class Frist : Fund
{
    public Fristtype Fristtype { get; set; }

    public string? Haendelse { get; set; }

    public int? Antal { get; set; }

    public Enhed? Enhed { get; set; }
}

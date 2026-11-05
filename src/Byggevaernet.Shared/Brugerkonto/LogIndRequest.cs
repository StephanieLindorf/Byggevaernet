namespace Byggevaernet.Shared.Brugerkonto;

public sealed class LogIndRequest
{
    public string Email { get; set; } = string.Empty;

    public string Adgangskode { get; set; } = string.Empty;
}

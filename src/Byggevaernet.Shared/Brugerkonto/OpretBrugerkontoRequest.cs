namespace Byggevaernet.Shared.Brugerkonto;

public sealed class OpretBrugerkontoRequest
{
    public string Email { get; set; } = string.Empty;

    public string Adgangskode { get; set; } = string.Empty;

    public string GentagAdgangskode { get; set; } = string.Empty;
}

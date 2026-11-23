namespace Byggevaernet.Evaluering;

public sealed record EvalueringsrapportOverskrift(
    DateTimeOffset Tidspunkt,
    string Model,
    int Kontekstvindue,
    decimal Temperatur,
    bool Think,
    string SystempromptSha256,
    string SkemaSha256);

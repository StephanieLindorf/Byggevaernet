namespace Byggevaernet.Evaluering;

public sealed record EvalueringsDokumentMaaling(
    string Dokumentnavn,
    EvalueringsUdfald Udfald,
    TimeSpan Svartid,
    int Modelfund,
    int Fundne,
    int Oversete,
    int Falske);

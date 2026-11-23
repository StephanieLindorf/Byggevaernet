namespace Byggevaernet.Evaluering;

public sealed record EvalueringsFundtypeMaaling(
    EvalueringsFundtype Fundtype,
    int Fundne,
    int Oversete,
    int Falske,
    EvalueringsAndel Praecision,
    EvalueringsAndel Recall);

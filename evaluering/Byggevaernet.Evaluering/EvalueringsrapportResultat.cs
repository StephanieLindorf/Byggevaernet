namespace Byggevaernet.Evaluering;

public sealed record EvalueringsrapportResultat(
    IReadOnlyList<EvalueringsFundtypeMaaling> FundtypeMaalinger,
    EvalueringsAndel KorrektSide,
    EvalueringsAndel VerificeredeCitater,
    EvalueringsAndel KorrektFristtype,
    EvalueringsAndel DokumenterMedGyldigtSvar,
    IReadOnlyList<EvalueringsUdfaldMaaling> DokumenterPrUdfald,
    IReadOnlyList<EvalueringsDokumentMaaling> Dokumenter,
    IReadOnlyList<EvalueringsOversetFund> OverseteFund,
    IReadOnlyList<EvalueringsFalskFund> FalskeFund);

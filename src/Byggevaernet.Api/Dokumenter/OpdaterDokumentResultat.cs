using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Dokumenter;

public sealed record OpdaterDokumentResultat(
    bool DokumentFindes,
    DokumentDto? Dokument,
    IReadOnlyList<string> Fejlbeskeder)
{
    public static OpdaterDokumentResultat IkkeFundet() =>
        new(false, null, []);

    public static OpdaterDokumentResultat Fejlet(IReadOnlyList<string> fejlbeskeder) =>
        new(true, null, fejlbeskeder);

    public static OpdaterDokumentResultat Opdateret(DokumentDto dokument) =>
        new(true, dokument, []);
}

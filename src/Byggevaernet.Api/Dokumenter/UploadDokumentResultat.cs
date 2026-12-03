using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Api.Dokumenter;

public sealed class UploadDokumentResultat
{
    private UploadDokumentResultat(
        DokumentDto? dokument,
        IReadOnlyList<string> fejlbeskeder)
    {
        Dokument = dokument;
        Fejlbeskeder = fejlbeskeder;
    }

    public DokumentDto? Dokument { get; }

    public IReadOnlyList<string> Fejlbeskeder { get; }

    public bool ErVellykket => Dokument is not null;

    public static UploadDokumentResultat Vellykket(DokumentDto dokument) =>
        new(dokument, []);

    public static UploadDokumentResultat Fejlet(IReadOnlyList<string> fejlbeskeder) =>
        new(null, fejlbeskeder);
}

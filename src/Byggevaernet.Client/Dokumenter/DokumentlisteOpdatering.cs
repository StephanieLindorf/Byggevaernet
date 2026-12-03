using Byggevaernet.Shared.Dokumenter;

namespace Byggevaernet.Client.Dokumenter;

public static class DokumentlisteOpdatering
{
    public static IReadOnlyList<DokumentDto> Erstat(
        IReadOnlyList<DokumentDto> liste,
        DokumentDto opdateret)
    {
        var resultat = liste.ToArray();
        var indeks = Array.FindIndex(
            resultat,
            dokument => dokument.Id == opdateret.Id);

        if (indeks >= 0)
        {
            resultat[indeks] = opdateret;
        }

        return resultat;
    }
}

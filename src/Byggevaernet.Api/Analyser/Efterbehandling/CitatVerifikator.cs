namespace Byggevaernet.Api.Analyser.Efterbehandling;

public static class CitatVerifikator
{
    public static bool ErVerificeret(string citat, string? sidetekst)
    {
        if (sidetekst is null)
        {
            return false;
        }

        var normaliseretCitat = CitatNormalisering.Normaliser(citat);
        var normaliseretSidetekst = CitatNormalisering.Normaliser(sidetekst);
        return normaliseretCitat.Length > 0
            && normaliseretSidetekst.Contains(normaliseretCitat, StringComparison.Ordinal);
    }
}

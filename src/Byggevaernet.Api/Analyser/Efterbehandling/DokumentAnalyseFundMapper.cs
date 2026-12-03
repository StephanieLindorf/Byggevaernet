using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser.Efterbehandling;

public static class DokumentAnalyseFundMapper
{
    public static IReadOnlyList<Fund> OpretFund(
        Guid analyseId,
        DokumentAnalyseResultat resultat,
        IEnumerable<Side> sider)
    {
        var siderEfterNummer = sider.ToDictionary(side => side.Sidenummer);
        var fund = new List<Fund>();

        foreach (var frist in resultat.Frister)
        {
            var side = siderEfterNummer.GetValueOrDefault(frist.Sidenummer);
            fund.Add(new Frist
            {
                Id = Guid.NewGuid(),
                AnalyseId = analyseId,
                Beskrivelse = frist.Beskrivelse,
                Citat = frist.Citat,
                Sidenummer = frist.Sidenummer,
                SideId = side?.Id,
                Side = side,
                Verificeret = CitatVerifikator.ErVerificeret(frist.Citat, side?.Tekst),
                Fristtype = frist.Fristtype,
                Haendelse = frist.Haendelse,
                Antal = frist.Antal,
                Enhed = frist.Enhed
            });
        }

        foreach (var forhold in resultat.OekonomiskeForhold)
        {
            var side = siderEfterNummer.GetValueOrDefault(forhold.Sidenummer);
            fund.Add(new OekonomiskForhold
            {
                Id = Guid.NewGuid(),
                AnalyseId = analyseId,
                Beskrivelse = forhold.Beskrivelse,
                Citat = forhold.Citat,
                Sidenummer = forhold.Sidenummer,
                SideId = side?.Id,
                Side = side,
                Verificeret = CitatVerifikator.ErVerificeret(forhold.Citat, side?.Tekst),
                Forklaring = forhold.Forklaring
            });
        }

        return fund;
    }
}

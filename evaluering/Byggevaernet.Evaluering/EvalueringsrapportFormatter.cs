using System.Globalization;
using System.Text;

namespace Byggevaernet.Evaluering;

public static class EvalueringsrapportFormatter
{
    private static readonly CultureInfo Dansk = CultureInfo.GetCultureInfo("da-DK");

    public static string Formater(
        EvalueringsrapportResultat resultat,
        EvalueringsrapportOverskrift overskrift)
    {
        ArgumentNullException.ThrowIfNull(resultat);
        ArgumentNullException.ThrowIfNull(overskrift);

        var tekst = new StringBuilder();
        tekst.Append("# Evalueringsrapport\n\n");
        tekst.Append(
            $"- Tidspunkt: {overskrift.Tidspunkt.ToString(
                "yyyy-MM-dd HH:mm:ss zzz",
                CultureInfo.InvariantCulture)}\n");
        tekst.Append($"- Model: {Tabeltekst(overskrift.Model)}\n");
        tekst.Append($"- Kontekstvindue: {overskrift.Kontekstvindue}\n");
        tekst.Append($"- Temperatur: {overskrift.Temperatur.ToString(Dansk)}\n");
        tekst.Append($"- Think: {overskrift.Think}\n");
        tekst.Append($"- Systemprompt SHA-256: {overskrift.SystempromptSha256}\n");
        tekst.Append($"- Skema SHA-256: {overskrift.SkemaSha256}\n\n");
        tekst.Append("## Målinger pr. fundtype\n\n");
        tekst.Append("| Fundtype | Fundne | Oversete | Falske | Præcision | Recall |\n");
        tekst.Append("| --- | ---: | ---: | ---: | ---: | ---: |\n");

        foreach (var maaling in resultat.FundtypeMaalinger)
        {
            tekst.Append(
                $"| {FundtypeTekst(maaling.Fundtype)} | {maaling.Fundne} | " +
                $"{maaling.Oversete} | {maaling.Falske} | " +
                $"{FormaterAndel(maaling.Praecision)} | " +
                $"{FormaterAndel(maaling.Recall)} |\n");
        }

        tekst.Append("\n## Øvrige målinger\n\n");
        tekst.Append($"- Korrekt side: {FormaterAndel(resultat.KorrektSide)}\n");
        tekst.Append(
            $"- Verificerede citater: " +
            $"{FormaterAndel(resultat.VerificeredeCitater)}\n");
        tekst.Append(
            $"- Korrekt fristtype: " +
            $"{FormaterAndel(resultat.KorrektFristtype)}\n");
        tekst.Append(
            $"- Dokumenter med gyldigt svar: " +
            $"{FormaterAndel(resultat.DokumenterMedGyldigtSvar)}\n\n");
        tekst.Append("| Udfald | Antal |\n");
        tekst.Append("| --- | ---: |\n");

        foreach (var maaling in resultat.DokumenterPrUdfald)
        {
            tekst.Append($"| {maaling.Udfald} | {maaling.Antal} |\n");
        }

        tekst.Append("\n## Pr. dokument\n\n");
        tekst.Append(
            "| Dokument | Udfald | Svartid (sek.) | Modelfund | Fundne | " +
            "Oversete | Falske |\n");
        tekst.Append("| --- | --- | ---: | ---: | ---: | ---: | ---: |\n");

        foreach (var dokument in resultat.Dokumenter)
        {
            tekst.Append(
                $"| {Tabeltekst(dokument.Dokumentnavn)} | {dokument.Udfald} | " +
                $"{dokument.Svartid.TotalSeconds.ToString("0.0", Dansk)} | " +
                $"{dokument.Modelfund} | {dokument.Fundne} | " +
                $"{dokument.Oversete} | {dokument.Falske} |\n");
        }

        tekst.Append("\n## Oversete fund\n\n");
        tekst.Append("| Dokument | Facit-id | Fundtype | Side |\n");
        tekst.Append("| --- | --- | --- | ---: |\n");

        foreach (var fund in resultat.OverseteFund)
        {
            tekst.Append(
                $"| {Tabeltekst(fund.Dokumentnavn)} | " +
                $"{Tabeltekst(fund.FacitId)} | " +
                $"{FundtypeTekst(fund.Fundtype)} | {fund.Side} |\n");
        }

        tekst.Append("\n## Falske fund\n\n");
        tekst.Append(
            "| Dokument | Fundtype | Side | Citat | Verificeret | Begrundelse |\n");
        tekst.Append("| --- | --- | ---: | --- | --- | --- |\n");

        foreach (var fund in resultat.FalskeFund)
        {
            tekst.Append(
                $"| {Tabeltekst(fund.Dokumentnavn)} | " +
                $"{FundtypeTekst(fund.Fundtype)} | {fund.Side} | " +
                $"{Tabeltekst(fund.Citat)} | " +
                $"{(fund.Verificeret ? "Ja" : "Nej")} | " +
                $"{Tabeltekst(fund.Begrundelse ?? string.Empty)} |\n");
        }

        return tekst.ToString();
    }

    private static string FormaterAndel(EvalueringsAndel andel)
    {
        if (andel.Naevner == 0)
        {
            return "N/A";
        }

        var procent = 100.0 * andel.Taeller / andel.Naevner;
        return $"{andel.Taeller}/{andel.Naevner} " +
            $"({procent.ToString("0.0", Dansk)} %)";
    }

    private static string Tabeltekst(string tekst) =>
        tekst
            .Replace("\r\n", " ")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace("|", "\\|");

    private static string FundtypeTekst(EvalueringsFundtype fundtype) =>
        fundtype switch
        {
            EvalueringsFundtype.Frist => "Frister",
            EvalueringsFundtype.OekonomiskForhold => "Økonomiske forhold",
            _ => fundtype.ToString()
        };
}

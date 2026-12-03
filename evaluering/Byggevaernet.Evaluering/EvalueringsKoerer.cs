using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Byggevaernet.Shared.Dokumenter;
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Dokumenter.Pdf;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Evaluering;

public sealed class EvalueringsKoerer(
    IDokumentAnalysator analysator,
    string dokumentmappe,
    string outputmappe,
    TextWriter opsummering)
{
    private const string Facitendelse = ".facit.json";
    private readonly PdfDokumentBehandler pdfBehandler = new();

    public async Task<IReadOnlyList<EvalueringsDokumentResultat>> KoerAsync(
        CancellationToken cancellationToken = default)
    {
        ValiderOutputmappe();
        var dokumenter = IndlaesOgValiderAlleDokumenter();
        Directory.CreateDirectory(outputmappe);
        var resultater = new List<EvalueringsDokumentResultat>();

        foreach (var dokument in dokumenter)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resultat = await AnalyserAsync(dokument, cancellationToken);
            resultater.Add(resultat);
            await opsummering.WriteLineAsync(
                $"{resultat.Dokumentnavn}: {resultat.Udfald}, " +
                $"{resultat.Modelfund.Count} modelfund, " +
                $"{resultat.Modelfund.Count(fund => fund.Verificeret)} verificerede, " +
                $"{resultat.Svartid.TotalMilliseconds:F0} ms");
            await opsummering.FlushAsync(cancellationToken);
        }

        return resultater;
    }

    private async Task<EvalueringsDokumentResultat> AnalyserAsync(
        Dokument dokument,
        CancellationToken cancellationToken)
    {
        var ur = Stopwatch.StartNew();
        try
        {
            var analyse = await analysator.AnalyserAsync(
                DokumentTekstBygger.Byg(dokument.Pdf.Sider),
                cancellationToken);
            ur.Stop();

            if (analyse.RaaModelsvar is not null)
            {
                GemRaasvar(dokument.Navn, analyse.RaaModelsvar);
            }

            var modelfund = analyse.Frister.Select(frist =>
                new EvalueringsModelfund(
                    EvalueringsFundtype.Frist,
                    frist.Citat,
                    frist.Sidenummer,
                    Verificeret(dokument, frist.Citat, frist.Sidenummer),
                    frist.Fristtype))
                .Concat(analyse.OekonomiskeForhold.Select(forhold =>
                    new EvalueringsModelfund(
                        EvalueringsFundtype.OekonomiskForhold,
                        forhold.Citat,
                        forhold.Sidenummer,
                        Verificeret(dokument, forhold.Citat, forhold.Sidenummer),
                        null)))
                .ToArray();

            return new(
                dokument.Navn,
                EvalueringsUdfald.Gyldigt,
                ur.Elapsed,
                modelfund,
                dokument.Facitfund,
                dokument.IkkeFund);
        }
        catch (UgyldigtDokumentAnalyseSvarException exception)
        {
            ur.Stop();
            GemRaasvar(dokument.Navn, exception.RaaModelsvar);
            return Fejlresultat(dokument, EvalueringsUdfald.UgyldigtSvar, ur.Elapsed);
        }
        catch (DokumentAnalyseTimeoutException)
        {
            ur.Stop();
            return Fejlresultat(dokument, EvalueringsUdfald.Timeout, ur.Elapsed);
        }
        catch (DokumentAnalyseKontekstOverskredetException)
        {
            ur.Stop();
            return Fejlresultat(
                dokument,
                EvalueringsUdfald.KontekstOverskredet,
                ur.Elapsed);
        }
    }

    private static EvalueringsDokumentResultat Fejlresultat(
        Dokument dokument,
        EvalueringsUdfald udfald,
        TimeSpan svartid) =>
        new(dokument.Navn, udfald, svartid, [], dokument.Facitfund, dokument.IkkeFund);

    private List<Dokument> IndlaesOgValiderAlleDokumenter()
    {
        if (!Directory.Exists(dokumentmappe))
        {
            throw Inputfejl($"Dokumentmappen '{dokumentmappe}' findes ikke.");
        }

        var pdfFiler = Directory.EnumerateFiles(dokumentmappe, "*.pdf")
            .ToDictionary(fil => Path.GetFileNameWithoutExtension(fil), StringComparer.Ordinal);
        var facitFiler = Directory.EnumerateFiles(dokumentmappe, $"*{Facitendelse}")
            .ToDictionary(
                fil => Path.GetFileName(fil)[..^Facitendelse.Length],
                StringComparer.Ordinal);

        foreach (var navn in pdfFiler.Keys.Except(facitFiler.Keys, StringComparer.Ordinal))
        {
            throw Inputfejl(
                $"PDF-filen '{Path.GetFileName(pdfFiler[navn])}' mangler facit.");
        }

        foreach (var navn in facitFiler.Keys.Except(pdfFiler.Keys, StringComparer.Ordinal))
        {
            throw Inputfejl(
                $"Facitfilen '{Path.GetFileName(facitFiler[navn])}' mangler PDF.");
        }

        var dokumenter = new List<Dokument>();
        foreach (var navn in pdfFiler.Keys.OrderBy(n => n, StringComparer.Ordinal))
        {
            var pdfFil = pdfFiler[navn];
            PdfDokumentResultat pdf;
            try
            {
                using var stream = File.OpenRead(pdfFil);
                pdf = pdfBehandler.Behandl(stream);
            }
            catch (InvalidDataException exception)
            {
                throw Inputfejl(
                    $"PDF-filen '{Path.GetFileName(pdfFil)}' kunne ikke indlæses.",
                    exception);
            }

            if (pdf.Analysegrundlag != Analysegrundlag.Analyserbar)
            {
                throw Inputfejl(
                    $"Dokumentet '{Path.GetFileName(pdfFil)}' er ikke analyserbart.");
            }

            var facit = LaesFacit(facitFiler[navn]);
            dokumenter.Add(new Dokument(navn, pdf, facit.Fund, facit.IkkeFund));
        }

        return dokumenter;
    }

    private static (IReadOnlyList<EvalueringsFacitfund> Fund, IReadOnlyList<IkkeFund> IkkeFund)
        LaesFacit(string fil)
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(fil));
            if (json.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("Facitroden skal være et objekt.");
            }

            var fund = LaesFund(json.RootElement);
            var ikkeFund = LaesIkkeFund(json.RootElement);
            var facitIder = new HashSet<string>(StringComparer.Ordinal);
            foreach (var facitfund in fund)
            {
                if (!facitIder.Add(facitfund.Id))
                {
                    throw new FormatException(
                        $"Facit-id'et '{facitfund.Id}' forekommer mere end én gang.");
                }
            }

            return (fund, ikkeFund);
        }
        catch (JsonException exception)
        {
            throw Inputfejl(
                $"Facitfilen '{Path.GetFileName(fil)}' indeholder ugyldig JSON.",
                exception);
        }
        catch (FormatException exception)
        {
            throw Inputfejl(
                $"Facitfilen '{Path.GetFileName(fil)}' er ugyldig: {exception.Message}",
                exception);
        }
    }

    private static List<EvalueringsFacitfund> LaesFund(JsonElement rod)
    {
        var fund = new List<EvalueringsFacitfund>();
        if (!rod.TryGetProperty("fund", out var liste)
            || liste.ValueKind == JsonValueKind.Null)
        {
            return fund;
        }

        KraevArray(liste, "fund");
        foreach (var item in liste.EnumerateArray())
        {
            KraevObjekt(item);
            var type = OversaetFundtype(KraevTekst(item, "fundtype"));
            Fristtype? fristtype = type == EvalueringsFundtype.Frist
                ? OversaetFristtype(KraevTekst(item, "fristtype"))
                : null;

            fund.Add(new(
                KraevTekst(item, "id"),
                type,
                KraevPositivtHeltal(item, "side"),
                KraevTekst(item, "citat"),
                fristtype,
                ValgfriTekst(item, "haendelse"),
                ValgfritHeltal(item, "antal"),
                LaesEnhed(item)));
        }

        return fund;
    }

    private static List<IkkeFund> LaesIkkeFund(JsonElement rod)
    {
        var resultater = new List<IkkeFund>();
        if (!rod.TryGetProperty("ikkeFund", out var liste)
            || liste.ValueKind == JsonValueKind.Null)
        {
            return resultater;
        }

        KraevArray(liste, "ikkeFund");
        foreach (var item in liste.EnumerateArray())
        {
            KraevObjekt(item);
            resultater.Add(new(
                KraevPositivtHeltal(item, "side"),
                KraevTekst(item, "citat"),
                KraevTekst(item, "begrundelse")));
        }

        return resultater;
    }

    private static EvalueringsFundtype OversaetFundtype(string vaerdi) =>
        vaerdi.ToLowerInvariant() switch
        {
            "frist" => EvalueringsFundtype.Frist,
            "oekonomi" => EvalueringsFundtype.OekonomiskForhold,
            _ => throw new FormatException($"Ukendt fundtype '{vaerdi}'.")
        };

    private static Fristtype OversaetFristtype(string vaerdi) =>
        vaerdi.ToLowerInvariant() switch
        {
            "absolut" => Fristtype.Absolut,
            "relativ" => Fristtype.Relativ,
            _ => throw new FormatException($"Ukendt fristtype '{vaerdi}'.")
        };

    private static Enhed? LaesEnhed(JsonElement item) =>
        ValgfriTekst(item, "enhed")?.ToLowerInvariant() switch
        {
            null => null,
            "dage" => Enhed.Dage,
            "uger" => Enhed.Uger,
            "maaneder" => Enhed.Maaneder,
            "hverdage" => Enhed.Hverdage,
            "arbejdsdage" => Enhed.Arbejdsdage,
            var vaerdi => throw new FormatException($"Ukendt enhed '{vaerdi}'.")
        };

    private static string KraevTekst(JsonElement objekt, string felt) =>
        ValgfriTekst(objekt, felt) is { Length: > 0 } tekst
            ? tekst
            : throw new FormatException($"Feltet '{felt}' mangler eller er tomt.");

    private static string? ValgfriTekst(JsonElement objekt, string felt)
    {
        if (!objekt.TryGetProperty(felt, out var element)
            || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : throw new FormatException($"Feltet '{felt}' skal være tekst.");
    }

    private static int KraevPositivtHeltal(JsonElement objekt, string felt) =>
        ValgfritHeltal(objekt, felt)
        ?? throw new FormatException($"Feltet '{felt}' mangler eller er ugyldigt.");

    private static int? ValgfritHeltal(JsonElement objekt, string felt)
    {
        if (!objekt.TryGetProperty(felt, out var element)
            || element.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out var vaerdi)
            && vaerdi >= 1
            ? vaerdi
            : throw new FormatException($"Feltet '{felt}' skal være et positivt heltal.");
    }

    private static void KraevArray(JsonElement element, string felt)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"Feltet '{felt}' skal være en liste.");
        }
    }

    private static void KraevObjekt(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("Et facitfund skal være et objekt.");
        }
    }

    private static bool Verificeret(Dokument dokument, string citat, int side) =>
        CitatVerifikator.ErVerificeret(
            citat,
            dokument.Pdf.Sider.FirstOrDefault(
                sideTekst => sideTekst.Sidenummer == side)?.Tekst);

    private void ValiderOutputmappe()
    {
        if (Directory.Exists(outputmappe)
            && Directory.EnumerateFileSystemEntries(outputmappe).Any())
        {
            throw Inputfejl($"Outputmappen '{outputmappe}' er ikke tom.");
        }
    }

    private void GemRaasvar(string navn, string raasvar) =>
        File.WriteAllText(
            Path.Combine(outputmappe, $"{navn}.raasvar.txt"),
            raasvar,
            new UTF8Encoding(false));

    private static EvalueringsInputException Inputfejl(
        string besked,
        Exception? indre = null) =>
        indre is null
            ? new EvalueringsInputException(besked)
            : new EvalueringsInputException(besked, indre);

    private sealed record Dokument(
        string Navn,
        PdfDokumentResultat Pdf,
        IReadOnlyList<EvalueringsFacitfund> Facitfund,
        IReadOnlyList<IkkeFund> IkkeFund);
}

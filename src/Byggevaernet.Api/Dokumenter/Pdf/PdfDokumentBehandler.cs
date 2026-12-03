using Byggevaernet.Shared.Dokumenter;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Byggevaernet.Api.Dokumenter.Pdf;

public sealed class PdfDokumentBehandler
{
    private const int MaksimaltAntalAnalyserbareSider = 15;
    private const int MinimumTegnPrSide = 20;

    public PdfDokumentResultat Behandl(Stream pdfStream)
    {
        List<UdtrukketSide> sider;
        try
        {
            using var pdf = PdfDocument.Open(pdfStream);
            sider = pdf.GetPages()
                .Select(side => new UdtrukketSide(
                    side.Number,
                    ContentOrderTextExtractor.GetText(side)))
                .ToList();
        }
        catch (PdfDocumentFormatException exception)
        {
            throw new InvalidDataException("Filen er ikke en gyldig PDF.", exception);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException("Filen er ikke en gyldig PDF.", exception);
        }

        if (sider.Count == 0)
        {
            throw new InvalidDataException("PDF-filen indeholder ingen sider.");
        }

        var tegnUdenBlanktegn = sider.Sum(side =>
            side.Tekst.Count(tegn => !char.IsWhiteSpace(tegn)));

        var analysegrundlag = sider.Count > MaksimaltAntalAnalyserbareSider
            ? Analysegrundlag.ForLang
            : tegnUdenBlanktegn < MinimumTegnPrSide * sider.Count
                ? Analysegrundlag.Scannet
                : Analysegrundlag.Analyserbar;

        return new PdfDokumentResultat(sider, analysegrundlag);
    }
}

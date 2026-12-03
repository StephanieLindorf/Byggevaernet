namespace Byggevaernet.Api.Analyser.Sprogmodel;

public sealed class DokumentAnalyseTimeoutException : Exception
{
    public DokumentAnalyseTimeoutException()
        : base("Ollama-kaldet overskred timeout.")
    {
    }
}

public sealed class DokumentAnalyseForbindelsesException : Exception
{
    public DokumentAnalyseForbindelsesException()
        : base("Ollama kunne ikke kontaktes.")
    {
    }
}

public sealed class UgyldigtDokumentAnalyseSvarException : Exception
{
    public UgyldigtDokumentAnalyseSvarException(string raaModelsvar)
        : base("Ollama returnerede et ugyldigt analysesvar.")
    {
        RaaModelsvar = raaModelsvar;
    }

    public string RaaModelsvar { get; }
}

public sealed class DokumentAnalyseKontekstOverskredetException : Exception
{
    public DokumentAnalyseKontekstOverskredetException()
        : base("Dokumentet indeholder for meget tekst til at kunne analyseres.")
    {
    }
}

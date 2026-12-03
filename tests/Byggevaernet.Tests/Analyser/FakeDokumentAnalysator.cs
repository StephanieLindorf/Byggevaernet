using System.Collections.Concurrent;
using Byggevaernet.Api.Data;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Dokumenter.Pdf;

namespace Byggevaernet.Tests.Analyser;

internal sealed class FakeDokumentAnalysator : IDokumentAnalysator
{
    private readonly ConcurrentDictionary<string, Guid> analyserEfterDokumenttekst =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DokumentAnalyseResultat> resultaterEfterDokumenttekst =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, TaskCompletionSource> starter =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> fejledeDokumenttekster =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Exception> undtagelserEfterDokumenttekst =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> returnerVedAnnullering =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, TaskCompletionSource> svarReturneret =
        new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<Guid> startedeAnalyser = new();
    private readonly ConcurrentQueue<string> dokumenttekster = new();
    private readonly TaskCompletionSource frigivelse =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Func<Guid, string>? hentDokumenttekst;
    private Func<string, Guid?>? findAnalyseId;

    public bool HoldesTilbage { get; set; }

    public IReadOnlyCollection<Guid> StartedeAnalyser => startedeAnalyser.ToArray();

    public int AntalKald => dokumenttekster.Count;

    public IReadOnlyCollection<string> Dokumenttekster => dokumenttekster.ToArray();

    public void AngivResultatFor(Guid analyseId, DokumentAnalyseResultat resultat)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        resultaterEfterDokumenttekst[dokumenttekst] = resultat;
    }

    public void AngivDokumenttekstopslag(DbContextOptions<ByggevaernetDbContext> options)
    {
        hentDokumenttekst = analyseId =>
        {
            using var context = new ByggevaernetDbContext(options);
            var analyse = context.Analyser
                .Include(analyse => analyse.Dokument)
                .ThenInclude(dokument => dokument.Sider)
                .Single(analyse => analyse.Id == analyseId);
            return DokumentTekstBygger.Byg(
                analyse.Dokument.Sider.Select(side =>
                    new UdtrukketSide(side.Sidenummer, side.Tekst)));
        };
        findAnalyseId = dokumenttekst =>
        {
            using var context = new ByggevaernetDbContext(options);
            return context.Analyser
                .Include(analyse => analyse.Dokument)
                .ThenInclude(dokument => dokument.Sider)
                .AsEnumerable()
                .Where(analyse => DokumentTekstBygger.Byg(
                    analyse.Dokument.Sider.Select(side =>
                        new UdtrukketSide(side.Sidenummer, side.Tekst))) == dokumenttekst)
                .Select(analyse => (Guid?)analyse.Id)
                .SingleOrDefault();
        };
    }

    public void FejlFor(Guid analyseId)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        fejledeDokumenttekster.TryAdd(dokumenttekst, 0);
    }

    public void FejlFor(Guid analyseId, Exception fejl)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        undtagelserEfterDokumenttekst[dokumenttekst] = fejl;
    }

    public void ReturnerVedAnnulleringFor(Guid analyseId)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        returnerVedAnnullering.TryAdd(dokumenttekst, 0);
    }

    public Task SvarReturneretFor(Guid analyseId)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        return svarReturneret.GetOrAdd(
                dokumenttekst,
                _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .Task;
    }

    public void Frigiv() => frigivelse.TrySetResult();

    public Task VentPaaStartAsync(Guid analyseId, CancellationToken cancellationToken)
    {
        var dokumenttekst = RegistrerAnalyse(analyseId);
        return starter.GetOrAdd(
                dokumenttekst,
                _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .Task.WaitAsync(cancellationToken);
    }

    public async Task<DokumentAnalyseResultat> AnalyserAsync(
        string dokumenttekst,
        CancellationToken cancellationToken)
    {
        var analyseId = FindAnalyse(dokumenttekst);
        KnytAnalyse(dokumenttekst, analyseId);

        dokumenttekster.Enqueue(dokumenttekst);
        startedeAnalyser.Enqueue(analyseId);
        starter.GetOrAdd(
            dokumenttekst,
            _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .TrySetResult();

        if (HoldesTilbage)
        {
            await frigivelse.Task.WaitAsync(cancellationToken);
        }

        if (returnerVedAnnullering.ContainsKey(dokumenttekst))
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
                .ContinueWith(_ => { }, CancellationToken.None);
        }

        if (fejledeDokumenttekster.ContainsKey(dokumenttekst))
        {
            throw new InvalidOperationException("Denne fejltekst må ikke vises eller logges.");
        }

        if (undtagelserEfterDokumenttekst.TryGetValue(dokumenttekst, out var fejl))
        {
            throw fejl;
        }

        var resultat = resultaterEfterDokumenttekst.GetValueOrDefault(
            dokumenttekst,
            DokumentAnalyseResultat.Tomt);
        svarReturneret.GetOrAdd(
                dokumenttekst,
                _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
            .TrySetResult();
        return resultat;
    }

    private Guid FindAnalyse(string dokumenttekst)
    {
        if (analyserEfterDokumenttekst.TryGetValue(dokumenttekst, out var analyseId))
        {
            return analyseId;
        }

        return findAnalyseId?.Invoke(dokumenttekst)
            ?? throw new InvalidOperationException(
                "Testanalysatoren kræver et opslagsgrundlag. Kald AngivDokumenttekstopslag først.");
    }

    private string RegistrerAnalyse(Guid analyseId)
    {
        var dokumenttekst = hentDokumenttekst?.Invoke(analyseId)
            ?? throw new InvalidOperationException(
                "Testanalysatoren kræver et opslagsgrundlag. Kald AngivDokumenttekstopslag først.");
        KnytAnalyse(dokumenttekst, analyseId);
        return dokumenttekst;
    }

    private void KnytAnalyse(string dokumenttekst, Guid analyseId)
    {
        if (!analyserEfterDokumenttekst.TryAdd(dokumenttekst, analyseId)
            && analyserEfterDokumenttekst[dokumenttekst] != analyseId)
        {
            throw new InvalidOperationException(
                "Testanalyser skal have forskellig dokumenttekst.");
        }
    }
}

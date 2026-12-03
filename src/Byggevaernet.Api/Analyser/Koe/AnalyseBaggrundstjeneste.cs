using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Api.Analyser.Sprogmodel;
using Byggevaernet.Api.Dokumenter.Pdf;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Api.Analyser.Koe;

public sealed class AnalyseBaggrundstjeneste(
    IServiceScopeFactory scopeFactory,
    AnalyseKoe analyseKoe,
    ILogger<AnalyseBaggrundstjeneste> logger) : BackgroundService
{
    private const string GenerelFejlbesked = "Analysen kunne ikke gennemføres. Start den igen.";
    private const string KontekstOverskredetFejlbesked =
        "Dokumentet indeholder for meget tekst til at kunne analyseres.";
    private const string Afbrudsbesked = "Analysen blev afbrudt. Start den igen.";

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await GenopretKoeAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var analyseId in analyseKoe.LaesAlleAsync(stoppingToken))
        {
            try
            {
                await AfviklSikkertAsync(analyseId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    throw new OperationCanceledException(stoppingToken);
                }

                logger.LogError("Analyse {AnalyseId} kunne ikke behandles.", analyseId);
            }
        }
    }

    private async Task GenopretKoeAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();

        var afbrudteAnalyser = await context.Analyser
            .Where(analyse => analyse.Status == AnalyseStatus.IGang)
            .ToListAsync(cancellationToken);
        foreach (var analyse in afbrudteAnalyser)
        {
            analyse.Status = AnalyseStatus.Fejlet;
            analyse.Fejlbesked = Afbrudsbesked;
        }

        if (afbrudteAnalyser.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        var afventendeAnalyser = await context.Analyser
            .Where(analyse => analyse.Status == AnalyseStatus.Afventer)
            .Select(analyse => new { analyse.Id, analyse.Oprettet })
            .ToListAsync(cancellationToken);

        foreach (var analyse in afventendeAnalyser
            .OrderBy(analyse => analyse.Oprettet)
            .ThenBy(analyse => analyse.Id))
        {
            analyseKoe.LaegIKoe(analyse.Id);
        }
    }

    private async Task AfviklSikkertAsync(Guid analyseId, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ByggevaernetDbContext>();

        try
        {
            var analyse = await context.Analyser
                .Include(analyse => analyse.Dokument)
                .ThenInclude(dokument => dokument.Sider)
                .SingleOrDefaultAsync(analyse => analyse.Id == analyseId, cancellationToken);
            if (analyse is null || analyse.Status != AnalyseStatus.Afventer)
            {
                return;
            }

            analyse.Status = AnalyseStatus.IGang;
            analyse.Fejlbesked = null;
            await context.SaveChangesAsync(cancellationToken);

            var analysator = scope.ServiceProvider.GetRequiredService<IDokumentAnalysator>();
            var dokumenttekst = DokumentTekstBygger.Byg(
                analyse.Dokument.Sider.Select(side =>
                    new UdtrukketSide(side.Sidenummer, side.Tekst)));
            var resultat = await analysator.AnalyserAsync(dokumenttekst, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            await using var transaction =
                await context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var fund = DokumentAnalyseFundMapper.OpretFund(
                    analyse.Id,
                    resultat,
                    analyse.Dokument.Sider);
                context.AddRange(fund);
                analyse.Status = AnalyseStatus.Faerdig;
                analyse.Fejlbesked = null;

                cancellationToken.ThrowIfCancellationRequested();
                await context.SaveChangesAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                await transaction.CommitAsync(CancellationToken.None);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            var fejlbesked = exception is DokumentAnalyseKontekstOverskredetException
                ? KontekstOverskredetFejlbesked
                : GenerelFejlbesked;
            logger.LogError(
                "Analyse {AnalyseId} fejlede med {Fejltype}.",
                analyseId,
                exception.GetType().Name);
            context.ChangeTracker.Clear();
            await MarkerFejletAsync(context, analyseId, fejlbesked, cancellationToken);
        }
    }

    private async Task MarkerFejletAsync(
        ByggevaernetDbContext context,
        Guid analyseId,
        string fejlbesked,
        CancellationToken cancellationToken)
    {
        try
        {
            var analyse = await context.Analyser
                .SingleOrDefaultAsync(analyse => analyse.Id == analyseId, cancellationToken);
            if (analyse is null)
            {
                return;
            }

            analyse.Status = AnalyseStatus.Fejlet;
            analyse.Fejlbesked = fejlbesked;
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            logger.LogError("Fejlstatus kunne ikke gemmes for analyse {AnalyseId}.", analyseId);
        }
    }
}

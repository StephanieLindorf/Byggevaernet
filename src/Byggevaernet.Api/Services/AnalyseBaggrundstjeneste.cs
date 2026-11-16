using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.EntityFrameworkCore;

namespace Byggevaernet.Api.Services;

public sealed class AnalyseBaggrundstjeneste(
    IServiceScopeFactory scopeFactory,
    AnalyseKoe analyseKoe,
    ILogger<AnalyseBaggrundstjeneste> logger) : BackgroundService
{
    private const string GenerelFejlbesked = "Analysen kunne ikke gennemføres. Start den igen.";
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
            _ = await analysator.AnalyserAsync(dokumenttekst, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            analyse.Status = AnalyseStatus.Faerdig;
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

            await MarkerFejletAsync(context, analyseId, cancellationToken);
        }
    }

    private async Task MarkerFejletAsync(
        ByggevaernetDbContext context,
        Guid analyseId,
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
            analyse.Fejlbesked = GenerelFejlbesked;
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

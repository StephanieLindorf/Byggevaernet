using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Globalization;
using Byggevaernet.Api.Analyser.Efterbehandling;
using Byggevaernet.Api.Analyser.Koe;
using Byggevaernet.Api.Dokumenter.Pdf;
using Byggevaernet.Api.Overblik;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Shared.Analyser;
using Byggevaernet.Shared.Overblik;

namespace Byggevaernet.Api.Dokumenter;

public sealed class DokumentService(
    ByggevaernetDbContext context,
    PdfDokumentBehandler pdfDokumentBehandler,
    AnalyseKoe analyseKoe,
    TimeProvider tidsudbyder)
{
    public async Task<UploadDokumentResultat> UploadAsync(
        string brugerId,
        IFormFile fil,
        DokumentKategori? kategori,
        CancellationToken cancellationToken)
    {
        if (fil.Length > DokumentKonstanter.MaksimalFilstoerrelseBytes)
        {
            return UploadDokumentResultat.Fejlet(["Filen må højst være 20 MB."]);
        }

        if (kategori.HasValue && !Enum.IsDefined(kategori.Value))
        {
            return UploadDokumentResultat.Fejlet(
                ["Den valgte dokumentkategori er ugyldig."]);
        }

        var navn = Path.GetFileName(fil.FileName);
        if (string.IsNullOrWhiteSpace(navn))
        {
            return UploadDokumentResultat.Fejlet(["Filnavnet mangler."]);
        }

        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return UploadDokumentResultat.Fejlet(["Byggeprojektet blev ikke fundet."]);
        }

        await using var filindhold = new MemoryStream();
        await fil.CopyToAsync(filindhold, cancellationToken);
        var filbytes = filindhold.ToArray();
        await using var pdfStream = new MemoryStream(filbytes, writable: false);

        PdfDokumentResultat pdfResultat;
        try
        {
            pdfResultat = pdfDokumentBehandler.Behandl(pdfStream);
        }
        catch (InvalidDataException)
        {
            return UploadDokumentResultat.Fejlet(["Filen er ikke en gyldig PDF."]);
        }

        var dokument = new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = navn,
            Kategori = kategori ?? DokumentKategori.Andet,
            Filstoerrelse = filbytes.LongLength,
            Uploadet = DateTimeOffset.UtcNow,
            AntalSider = pdfResultat.Sider.Count,
            Analysegrundlag = pdfResultat.Analysegrundlag,
            ByggeprojektId = byggeprojektId.Value,
            DokumentFil = new DokumentFil { Indhold = filbytes },
            Sider = pdfResultat.Sider
                .Select(side => new Side
                {
                    Id = Guid.NewGuid(),
                    Sidenummer = side.Sidenummer,
                    Tekst = side.Tekst
                })
                .ToList()
        };

        context.Dokumenter.Add(dokument);
        await context.SaveChangesAsync(cancellationToken);

        return UploadDokumentResultat.Vellykket(OpretDto(dokument));
    }

    public async Task<HentDokumentlisteResponse> HentListeAsync(
        string brugerId,
        CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return new HentDokumentlisteResponse([]);
        }

        var dokumenter = await context.Dokumenter
            .AsNoTracking()
            .Where(dokument => dokument.ByggeprojektId == byggeprojektId.Value)
            .Select(dokument => new DokumentDto(
                dokument.Id,
                dokument.Navn,
                dokument.Kategori,
                dokument.Filstoerrelse,
                dokument.Uploadet,
                dokument.AntalSider,
                dokument.Analysegrundlag))
            .ToListAsync(cancellationToken);

        var sorteredeDokumenter = dokumenter
            .OrderBy(dokument => dokument.Uploadet)
            .ThenBy(dokument => dokument.Navn)
            .ToList();

        return new HentDokumentlisteResponse(sorteredeDokumenter);
    }

    public async Task<DokumentDto?> HentDetaljerAsync(
        string brugerId,
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return null;
        }

        return await context.Dokumenter
            .AsNoTracking()
            .Where(dokument =>
                dokument.ByggeprojektId == byggeprojektId.Value
                && dokument.Id == dokumentId)
            .Select(dokument => new DokumentDto(
                dokument.Id,
                dokument.Navn,
                dokument.Kategori,
                dokument.Filstoerrelse,
                dokument.Uploadet,
                dokument.AntalSider,
                dokument.Analysegrundlag))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<StartAnalyseResultat> StartAnalyseAsync(
        string brugerId,
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        Guid analyseId;
        try
        {
            await using var transaktion = await context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
            if (byggeprojektId is null)
            {
                return StartAnalyseResultat.IkkeFundet;
            }

            var dokument = await context.Dokumenter
                .Include(dokument => dokument.Analyse)
                .SingleOrDefaultAsync(
                    dokument =>
                        dokument.ByggeprojektId == byggeprojektId.Value
                        && dokument.Id == dokumentId,
                    cancellationToken);
            if (dokument is null)
            {
                return StartAnalyseResultat.IkkeFundet;
            }

            if (dokument.Analysegrundlag != Analysegrundlag.Analyserbar)
            {
                var fejlbesked = dokument.Analysegrundlag switch
                {
                    Analysegrundlag.ForLang =>
                        "Dokumentet kan ikke analyseres, fordi det har mere end 15 sider.",
                    Analysegrundlag.Scannet =>
                        "Dokumentet kan ikke analyseres, fordi det er scannet.",
                    _ => "Dokumentet kan ikke analyseres."
                };
                return StartAnalyseResultat.Fejlet(fejlbesked);
            }

            if (dokument.Analyse is { Status: AnalyseStatus.Afventer or AnalyseStatus.IGang })
            {
                return StartAnalyseResultat.Fejlet(
                    "Dokumentet har allerede en analyse, der afventer eller er i gang.");
            }

            if (dokument.Analyse is not null)
            {
                context.Analyser.Remove(dokument.Analyse);
                await context.SaveChangesAsync(cancellationToken);
            }

            var analyse = new Analyse
            {
                Id = Guid.NewGuid(),
                DokumentId = dokument.Id,
                Oprettet = DateTimeOffset.UtcNow,
                Status = AnalyseStatus.Afventer
            };
            context.Analyser.Add(analyse);
            await context.SaveChangesAsync(cancellationToken);
            await transaktion.CommitAsync(cancellationToken);
            analyseId = analyse.Id;
        }
        catch (DbUpdateException)
        {
            context.ChangeTracker.Clear();
            var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
            if (byggeprojektId is null || !await context.Analyser.AnyAsync(
                    analyse =>
                        analyse.DokumentId == dokumentId
                        && analyse.Dokument.ByggeprojektId == byggeprojektId.Value
                        && (analyse.Status == AnalyseStatus.Afventer
                            || analyse.Status == AnalyseStatus.IGang),
                    cancellationToken))
            {
                throw;
            }

            return StartAnalyseResultat.Fejlet(
                "Dokumentet har allerede en analyse, der afventer eller er i gang.");
        }

        analyseKoe.LaegIKoe(analyseId);
        return StartAnalyseResultat.Startet(analyseId);
    }

    public async Task<(bool DokumentFindes, HentAnalyseStatusResponse? Status)>
        HentAnalyseStatusAsync(
            string brugerId,
            Guid dokumentId,
            CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return (false, null);
        }

        var dokument = await context.Dokumenter
            .AsNoTracking()
            .Where(dokument =>
                dokument.ByggeprojektId == byggeprojektId.Value
                && dokument.Id == dokumentId)
            .Select(dokument => new
            {
                Status = dokument.Analyse == null
                    ? (AnalyseStatus?)null
                    : dokument.Analyse.Status,
                Fejlbesked = dokument.Analyse == null
                    ? null
                    : dokument.Analyse.Fejlbesked
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (dokument is null)
        {
            return (false, null);
        }

        return (true, dokument.Status is null
            ? null
            : new HentAnalyseStatusResponse(dokument.Status.Value, dokument.Fejlbesked));
    }

    public async Task<(bool DokumentFindes, HentAnalyseFundResponse? Fund)>
        HentAnalyseFundAsync(
            string brugerId,
            Guid dokumentId,
            CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return (false, null);
        }

        var dokument = await context.Dokumenter
            .AsNoTracking()
            .Where(dokument =>
                dokument.ByggeprojektId == byggeprojektId.Value
                && dokument.Id == dokumentId)
            .Select(dokument => new
            {
                AnalyseId = dokument.Analyse == null
                    ? (Guid?)null
                    : dokument.Analyse.Id,
                Status = dokument.Analyse == null
                    ? (AnalyseStatus?)null
                    : dokument.Analyse.Status
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (dokument is null)
        {
            return (false, null);
        }

        if (dokument.Status != AnalyseStatus.Faerdig)
        {
            return (true, new HentAnalyseFundResponse(null, null));
        }

        var analyseId = dokument.AnalyseId!.Value;
        var frister = await context.Fund
            .AsNoTracking()
            .OfType<Frist>()
            .Where(fund => fund.AnalyseId == analyseId)
            .OrderBy(fund => fund.Sidenummer)
            .ThenBy(fund => fund.Citat)
            .Select(fund => new FristDto(
                fund.Beskrivelse,
                fund.Citat,
                fund.Sidenummer,
                fund.Verificeret,
                fund.Fristtype,
                fund.Haendelse,
                fund.Antal,
                fund.Enhed))
            .ToListAsync(cancellationToken);

        var oekonomiskeForhold = await context.Fund
            .AsNoTracking()
            .OfType<OekonomiskForhold>()
            .Where(fund => fund.AnalyseId == analyseId)
            .OrderBy(fund => fund.Sidenummer)
            .ThenBy(fund => fund.Citat)
            .Select(fund => new OekonomiskForholdDto(
                fund.Beskrivelse,
                fund.Citat,
                fund.Sidenummer,
                fund.Verificeret,
                fund.Forklaring))
            .ToListAsync(cancellationToken);

        return (true, new HentAnalyseFundResponse(frister, oekonomiskeForhold));
    }

    public async Task<HentOverblikResponse> HentOverblikAsync(
        string brugerId,
        CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return new HentOverblikResponse(0, [], []);
        }

        var dokumenter = await context.Dokumenter
            .AsNoTracking()
            .Where(dokument =>
                dokument.ByggeprojektId == byggeprojektId.Value
                && dokument.Analyse != null
                && dokument.Analyse.Status == AnalyseStatus.Faerdig)
            .Select(dokument => new
            {
                dokument.Id,
                dokument.Navn,
                Frister = dokument.Analyse!.Fund
                    .OfType<Frist>()
                    .Select(fund => new FristDto(
                        fund.Beskrivelse,
                        fund.Citat,
                        fund.Sidenummer,
                        fund.Verificeret,
                        fund.Fristtype,
                        fund.Haendelse,
                        fund.Antal,
                        fund.Enhed))
                    .ToList(),
                OekonomiskeForhold = dokument.Analyse!.Fund
                    .OfType<OekonomiskForhold>()
                    .Select(fund => new OekonomiskForholdDto(
                        fund.Beskrivelse,
                        fund.Citat,
                        fund.Sidenummer,
                        fund.Verificeret,
                        fund.Forklaring))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var danskSammenligner = StringComparer.Create(
            CultureInfo.GetCultureInfo("da-DK"),
            ignoreCase: true);
        var iDag = FristStatusBeregner.HentDagsDato(tidsudbyder);

        var frister = dokumenter
            .SelectMany(dokument => dokument.Frister.Select(frist =>
            {
                var datoresultat = FristDatoAflaeser.Aflaes(
                    frist.Citat,
                    frist.Fristtype,
                    frist.Enhed);
                var overblikFrist = new OverblikFristDto(
                    dokument.Id,
                    dokument.Navn,
                    frist);

                return datoresultat.Dato is DateOnly dato
                    ? overblikFrist with
                    {
                        Dato = dato,
                        Status = FristStatusBeregner.Beregn(dato, iDag)
                    }
                    : overblikFrist with { Aarsag = datoresultat.Aarsag };
            }))
            .OrderBy(item => item.Dato is null)
            .ThenBy(item => item.Dato)
            .ThenBy(item => item.Dokumentnavn, danskSammenligner)
            .ThenBy(item => item.Frist.Sidenummer)
            .ThenBy(item => item.Frist.Citat, danskSammenligner)
            .ToList();

        var oekonomiskeForhold = dokumenter
            .SelectMany(dokument => dokument.OekonomiskeForhold.Select(forhold =>
                new OverblikOekonomiskForholdDto(dokument.Id, dokument.Navn, forhold)))
            .OrderBy(item => item.Dokumentnavn, danskSammenligner)
            .ThenBy(item => item.Forhold.Sidenummer)
            .ThenBy(item => item.Forhold.Citat, danskSammenligner)
            .ToList();

        return new HentOverblikResponse(
            dokumenter.Count,
            frister,
            oekonomiskeForhold);
    }

    public async Task<bool> SletAsync(
        string brugerId,
        Guid dokumentId,
        CancellationToken cancellationToken)
    {
        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return false;
        }

        var dokument = await context.Dokumenter
            .Where(dokument =>
                dokument.ByggeprojektId == byggeprojektId.Value
                && dokument.Id == dokumentId)
            .SingleOrDefaultAsync(cancellationToken);

        if (dokument is null)
        {
            return false;
        }

        context.Dokumenter.Remove(dokument);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<OpdaterDokumentResultat> OpdaterAsync(
        string brugerId,
        Guid dokumentId,
        OpdaterDokumentRequest request,
        CancellationToken cancellationToken)
    {
        var navn = (request.Navn ?? "").Trim();
        if (navn.Length == 0)
        {
            return OpdaterDokumentResultat.Fejlet(["Navnet må ikke være tomt."]);
        }

        if (navn.Length > DokumentKonstanter.MaksimalNavnlaengde)
        {
            return OpdaterDokumentResultat.Fejlet(
                ["Navnet må højst være 255 tegn."]);
        }

        if (request.Kategori is not DokumentKategori kategori
            || !Enum.IsDefined(kategori))
        {
            return OpdaterDokumentResultat.Fejlet(
                ["Den valgte dokumentkategori er ugyldig."]);
        }

        var byggeprojektId = await HentByggeprojektIdAsync(brugerId, cancellationToken);
        if (byggeprojektId is null)
        {
            return OpdaterDokumentResultat.IkkeFundet();
        }

        var dokument = await context.Dokumenter
            .Where(item =>
                item.ByggeprojektId == byggeprojektId.Value
                && item.Id == dokumentId)
            .SingleOrDefaultAsync(cancellationToken);
        if (dokument is null)
        {
            return OpdaterDokumentResultat.IkkeFundet();
        }

        dokument.Navn = navn;
        dokument.Kategori = kategori;
        await context.SaveChangesAsync(cancellationToken);

        return OpdaterDokumentResultat.Opdateret(OpretDto(dokument));
    }

    private Task<Guid?> HentByggeprojektIdAsync(
        string brugerId,
        CancellationToken cancellationToken) =>
        context.Byggeprojekter
            .Where(byggeprojekt => byggeprojekt.BrugerId == brugerId)
            .Select(byggeprojekt => (Guid?)byggeprojekt.Id)
            .SingleOrDefaultAsync(cancellationToken);

    private static DokumentDto OpretDto(Dokument dokument) =>
        new(
            dokument.Id,
            dokument.Navn,
            dokument.Kategori,
            dokument.Filstoerrelse,
            dokument.Uploadet,
            dokument.AntalSider,
            dokument.Analysegrundlag);
}

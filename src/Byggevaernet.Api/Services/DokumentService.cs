using Byggevaernet.Api.Data;
using Byggevaernet.Api.Models;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.EntityFrameworkCore;

namespace Byggevaernet.Api.Services;

public sealed class DokumentService(
    ByggevaernetDbContext context,
    PdfDokumentBehandler pdfDokumentBehandler)
{
    public const long MaksimalFilstoerrelseBytes = 20_971_520;

    public async Task<UploadDokumentResultat> UploadAsync(
        string brugerId,
        IFormFile fil,
        DokumentKategori? kategori,
        CancellationToken cancellationToken)
    {
        if (fil.Length > MaksimalFilstoerrelseBytes)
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

using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Data;

public class AnalyseModelTests
{
    [Fact]
    public void ADR_0011_AnalyseStatusHarDeForventedeVaerdier()
    {
        Assert.Equal(
            ["Afventer", "IGang", "Faerdig", "Fejlet"],
            Enum.GetNames<AnalyseStatus>());
    }

    [Fact]
    public void ADR_0008_AnalyseHarObligatoriskEnTilEnRelationMedKaskadesletning()
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new ByggevaernetDbContext(options);

        var foreignKey = context.Model
            .FindEntityType(typeof(Analyse))!
            .GetForeignKeys()
            .Single();

        Assert.True(foreignKey.IsUnique);
        Assert.True(foreignKey.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
        Assert.Equal(typeof(Dokument), foreignKey.PrincipalEntityType.ClrType);
    }

    [Fact]
    public async Task Analyse_DokumentHarHoestEnAnalyse()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ByggevaernetDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var dokument = OpretDokument();
        context.Add(dokument);
        await context.SaveChangesAsync();

        context.Analyser.Add(new Analyse
        {
            Id = Guid.NewGuid(),
            DokumentId = dokument.Id,
            Oprettet = DateTimeOffset.UtcNow,
            Status = AnalyseStatus.Afventer
        });
        await context.SaveChangesAsync();

        await using var duplicateContext = new ByggevaernetDbContext(options);
        duplicateContext.Analyser.Add(new Analyse
        {
            Id = Guid.NewGuid(),
            DokumentId = dokument.Id,
            Oprettet = DateTimeOffset.UtcNow,
            Status = AnalyseStatus.Afventer
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
    }

    [Fact]
    public async Task ADR_0008_AnalyseSlettesMedDokumentet()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ByggevaernetDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var dokument = OpretDokument();
        dokument.Analyse = new Analyse
        {
            Id = Guid.NewGuid(),
            Oprettet = DateTimeOffset.UtcNow,
            Status = AnalyseStatus.Afventer
        };
        context.Add(dokument);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var gemtDokument = await context.Dokumenter.SingleAsync();
        context.Remove(gemtDokument);
        await context.SaveChangesAsync();

        Assert.Empty(await context.Analyser.ToListAsync());
    }

    private static Dokument OpretDokument()
    {
        var bruger = new Bruger { Id = Guid.NewGuid().ToString() };
        var byggeprojekt = new Byggeprojekt
        {
            Id = Guid.NewGuid(),
            Bruger = bruger
        };

        return new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = "kontrakt.pdf",
            Byggeprojekt = byggeprojekt,
            DokumentFil = new DokumentFil { Indhold = [1, 2, 3] }
        };
    }
}

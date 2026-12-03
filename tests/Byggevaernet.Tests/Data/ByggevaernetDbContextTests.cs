using Byggevaernet.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Tests.Data;

public class ByggevaernetDbContextTests
{
    [Fact]
    public void ADR_0008_ByggeprojektHarObligatoriskEnTilEnRelationMedKaskadesletning()
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new ByggevaernetDbContext(options);

        var foreignKey = context.Model
            .FindEntityType(typeof(Byggeprojekt))!
            .GetForeignKeys()
            .Single();

        Assert.True(foreignKey.IsUnique);
        Assert.True(foreignKey.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
        Assert.Equal(typeof(Bruger), foreignKey.PrincipalEntityType.ClrType);
    }

    [Fact]
    public async Task ADR_0008_DokumentOgIndholdSlettesMedByggeprojektet()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ByggevaernetDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var bruger = new Bruger { Id = Guid.NewGuid().ToString() };
        var byggeprojekt = new Byggeprojekt
        {
            Id = Guid.NewGuid(),
            Bruger = bruger
        };
        var dokument = new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = "kontrakt.pdf",
            Byggeprojekt = byggeprojekt,
            DokumentFil = new DokumentFil { Indhold = [1, 2, 3] },
            Sider =
            [
                new Side { Sidenummer = 1, Tekst = "Dokumenttekst" }
            ]
        };

        context.Add(dokument);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var gemtProjekt = await context.Byggeprojekter.SingleAsync();
        context.Remove(gemtProjekt);
        await context.SaveChangesAsync();

        Assert.Empty(await context.Dokumenter.ToListAsync());
        Assert.Empty(await context.DokumentFiler.ToListAsync());
        Assert.Empty(await context.Sider.ToListAsync());
    }
}

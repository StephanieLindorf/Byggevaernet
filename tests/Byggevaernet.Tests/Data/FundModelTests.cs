using Byggevaernet.Api.Data;
using Byggevaernet.Shared.Dokumenter;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;
using Byggevaernet.Shared.Analyser;

namespace Byggevaernet.Tests.Data;

public class FundModelTests
{
    [Fact]
    public void ADR_0008_FundHarValgfriSideUdenKaskade()
    {
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new ByggevaernetDbContext(options);

        var fundEntity = context.Model.FindEntityType(typeof(Fund))!;
        var foreignKeys = fundEntity.GetForeignKeys();
        var sideForeignKey = foreignKeys
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Side));
        var analyseForeignKey = foreignKeys
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Analyse));

        Assert.Equal("Fund", fundEntity.GetTableName());
        Assert.Equal("Fundtype", fundEntity.GetDiscriminatorPropertyName());
        Assert.False(sideForeignKey.IsRequired);
        Assert.Equal(DeleteBehavior.NoAction, sideForeignKey.DeleteBehavior);
        Assert.True(analyseForeignKey.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, analyseForeignKey.DeleteBehavior);
    }

    [Fact]
    public async Task US_2_5_Kriterie9_SletningAfAnalyseSletterFundMenIkkeSide()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ByggevaernetDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ByggevaernetDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var bruger = new Bruger { Id = Guid.NewGuid().ToString() };
        var dokument = new Dokument
        {
            Id = Guid.NewGuid(),
            Navn = "kontrakt.pdf",
            Byggeprojekt = new Byggeprojekt
            {
                Id = Guid.NewGuid(),
                Bruger = bruger
            },
            DokumentFil = new DokumentFil { Indhold = [1] },
            Sider = [new Side { Sidenummer = 1, Tekst = "Citattekst" }]
        };
        dokument.Analyse = new Analyse
        {
            Id = Guid.NewGuid(),
            Status = AnalyseStatus.Faerdig,
            Fund =
            [
                new Frist
                {
                    Id = Guid.NewGuid(),
                    Beskrivelse = "Betaling",
                    Citat = "Citattekst",
                    Sidenummer = 1,
                    Side = dokument.Sider.Single(),
                    Fristtype = Fristtype.Absolut
                }
            ]
        };

        context.Add(dokument);
        await context.SaveChangesAsync();
        context.Remove(dokument.Analyse);
        await context.SaveChangesAsync();

        Assert.Empty(await context.Fund.ToListAsync());
        Assert.Single(await context.Sider.ToListAsync());
    }

    [Fact]
    public void ADR_0003_FristHarIngenDatofelter()
    {
        var properties = typeof(Frist).GetProperties();

        Assert.DoesNotContain(properties, property =>
            property.Name.Contains("Dato", StringComparison.OrdinalIgnoreCase));
    }
}

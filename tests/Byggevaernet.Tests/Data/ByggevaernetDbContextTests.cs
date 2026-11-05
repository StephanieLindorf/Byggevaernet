using Byggevaernet.Api.Data;
using Byggevaernet.Api.Models;
using Microsoft.EntityFrameworkCore;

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
}

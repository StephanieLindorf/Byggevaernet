using Byggevaernet.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Byggevaernet.Api.Data;

public class ByggevaernetDbContext(DbContextOptions<ByggevaernetDbContext> options)
    : IdentityDbContext<Bruger>(options)
{
    public DbSet<Byggeprojekt> Byggeprojekter => Set<Byggeprojekt>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Byggeprojekt>(entity =>
        {
            entity.HasKey(byggeprojekt => byggeprojekt.Id);

            entity.HasOne(byggeprojekt => byggeprojekt.Bruger)
                .WithOne(bruger => bruger.Byggeprojekt)
                .HasForeignKey<Byggeprojekt>(byggeprojekt => byggeprojekt.BrugerId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

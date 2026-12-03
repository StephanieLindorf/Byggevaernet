using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Byggevaernet.Api.Analyser;
using Byggevaernet.Api.Brugerkonto;
using Byggevaernet.Api.Dokumenter;

namespace Byggevaernet.Api.Data;

public class ByggevaernetDbContext(DbContextOptions<ByggevaernetDbContext> options)
    : IdentityDbContext<Bruger>(options)
{
    public DbSet<Byggeprojekt> Byggeprojekter => Set<Byggeprojekt>();

    public DbSet<Dokument> Dokumenter => Set<Dokument>();

    public DbSet<DokumentFil> DokumentFiler => Set<DokumentFil>();

    public DbSet<Side> Sider => Set<Side>();

    public DbSet<Analyse> Analyser => Set<Analyse>();

    public DbSet<Fund> Fund => Set<Fund>();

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

        builder.Entity<Dokument>(entity =>
        {
            entity.HasKey(dokument => dokument.Id);

            entity.Property(dokument => dokument.Navn)
                .IsRequired();

            entity.HasOne(dokument => dokument.Byggeprojekt)
                .WithMany(byggeprojekt => byggeprojekt.Dokumenter)
                .HasForeignKey(dokument => dokument.ByggeprojektId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(dokument => dokument.DokumentFil)
                .WithOne(dokumentFil => dokumentFil.Dokument)
                .HasForeignKey<DokumentFil>(dokumentFil => dokumentFil.DokumentId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(dokument => dokument.Sider)
                .WithOne(side => side.Dokument)
                .HasForeignKey(side => side.DokumentId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DokumentFil>(entity =>
        {
            entity.HasKey(dokumentFil => dokumentFil.DokumentId);
        });

        builder.Entity<Side>(entity =>
        {
            entity.HasKey(side => side.Id);
            entity.HasIndex(side => new { side.DokumentId, side.Sidenummer })
                .IsUnique();
        });

        builder.Entity<Analyse>(entity =>
        {
            entity.HasKey(analyse => analyse.Id);

            entity.HasOne(analyse => analyse.Dokument)
                .WithOne(dokument => dokument.Analyse)
                .HasForeignKey<Analyse>(analyse => analyse.DokumentId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(analyse => analyse.Fund)
                .WithOne(fund => fund.Analyse)
                .HasForeignKey(fund => fund.AnalyseId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Fund>(entity =>
        {
            entity.HasKey(fund => fund.Id);

            entity.Property(fund => fund.Beskrivelse)
                .IsRequired();

            entity.Property(fund => fund.Citat)
                .IsRequired();

            entity.HasOne(fund => fund.Side)
                .WithMany()
                .HasForeignKey(fund => fund.SideId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasDiscriminator<string>("Fundtype")
                .HasValue<Frist>("Frist")
                .HasValue<OekonomiskForhold>("OekonomiskForhold");
        });
    }
}

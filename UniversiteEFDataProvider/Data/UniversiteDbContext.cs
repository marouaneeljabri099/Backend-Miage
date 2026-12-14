using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UniversiteEFDataProvider.Entities;
using Microsoft.Extensions.Logging;
using UniversiteDomain.Entities;

namespace UniversiteEFDataProvider.Data;

public class UniversiteDbContext(DbContextOptions<UniversiteDbContext> options) : IdentityDbContext<UniversiteUser, UniversiteRole, string>(options)
{
    private static readonly ILoggerFactory ConsoleLogger = LoggerFactory.Create(builder =>
        builder.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Information).AddConsole());

    public DbSet<Etudiant> Etudiants => Set<Etudiant>();
    public DbSet<Parcours> Parcours => Set<Parcours>();
    public DbSet<Ue> Ues => Set<Ue>();
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.EnableDetailedErrors();
        if (Environment.GetEnvironmentVariable("UNIVERSITE_EF_LOG_SQL") == "1")
            optionsBuilder.UseLoggerFactory(ConsoleLogger);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<UniversiteUser>().HasOne(u => u.Etudiant).WithOne()
            .HasForeignKey<UniversiteUser>(u => u.EtudiantId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Etudiant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.NumEtud).HasMaxLength(40).IsRequired();
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.HasIndex(x => x.NumEtud).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.ParcoursSuivi).WithMany(p => p.Inscrits).IsRequired(false);
        });

        modelBuilder.Entity<Parcours>(p =>
        {
            p.HasKey(x => x.Id);
            p.Property(x => x.NomParcours).HasMaxLength(150).IsRequired();
            p.HasIndex(x => new { x.NomParcours, x.AnneeFormation }).IsUnique();
            p.HasMany(x => x.UesEnseignees).WithMany(x => x.EnseigneeDans);
        });

        modelBuilder.Entity<Ue>(u =>
        {
            u.HasKey(x => x.Id);
            u.Property(x => x.NumeroUe).HasMaxLength(40).IsRequired();
            u.HasIndex(x => x.NumeroUe).IsUnique();
        });

        modelBuilder.Entity<Note>(n =>
        {
            n.HasKey(x => new { x.EtudiantId, x.UeId });
            n.Property(x => x.Valeur).HasPrecision(5, 2);
            n.HasOne(x => x.Etudiant).WithMany(e => e.Notes).HasForeignKey(x => x.EtudiantId);
            n.HasOne(x => x.Ue).WithMany(u => u.Notes).HasForeignKey(x => x.UeId);
        });
    }
}

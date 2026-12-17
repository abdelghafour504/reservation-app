
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Models;

namespace ReservationApp.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Etablissement> Etablissements => Set<Etablissement>();
    public DbSet<Ressource> Ressources => Set<Ressource>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Seance> Seances => Set<Seance>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Conversions des prix pour SQLite
        builder.Entity<Ressource>()
            .Property(r => r.PrixParNuit)
            .HasConversion<double>();

        builder.Entity<Ressource>()
            .Property(r => r.PrixParSeance)
            .HasConversion<double>();

        builder.Entity<Reservation>()
            .Property(r => r.PrixTotal)
            .HasConversion<double>();

        // Relation Etablissement - Ressources
        builder.Entity<Etablissement>()
            .HasMany(e => e.Ressources)
            .WithOne(r => r.Etablissement)
            .HasForeignKey(r => r.EtablissementId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relation Ressource - Reservations
        builder.Entity<Reservation>()
            .HasOne(r => r.Ressource)
            .WithMany(x => x.Reservations)
            .HasForeignKey(r => r.RessourceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relation Client - Reservations
        builder.Entity<Reservation>()
            .HasOne(r => r.Client)
            .WithMany()
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relation Gerant - Etablissements
        builder.Entity<Etablissement>()
            .HasOne(e => e.Gerant)
            .WithMany()
            .HasForeignKey(e => e.GerantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relation Reservation - Seances
        builder.Entity<Reservation>()
            .HasMany(r => r.Seances)
            .WithOne(s => s.Reservation)
            .HasForeignKey(s => s.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

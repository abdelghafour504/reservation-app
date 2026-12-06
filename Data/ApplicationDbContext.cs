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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);   // indispensable pour Identity

        // SQLite ne gère pas bien decimal (SUM, tri) : on stocke en double
        builder.Entity<Ressource>().Property(r => r.PrixParNuit).HasConversion<double>();
        builder.Entity<Reservation>().Property(r => r.PrixTotal).HasConversion<double>();

        // Un établissement et ses ressources
        builder.Entity<Etablissement>()
            .HasMany(e => e.Ressources)
            .WithOne(r => r.Etablissement)
            .HasForeignKey(r => r.EtablissementId)
            .OnDelete(DeleteBehavior.Cascade);

        // On ne supprime pas une ressource qui a des réservations
        builder.Entity<Reservation>()
            .HasOne(r => r.Ressource)
            .WithMany(x => x.Reservations)
            .HasForeignKey(r => r.RessourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Reservation>()
            .HasOne(r => r.Client)
            .WithMany()
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Etablissement>()
            .HasOne(e => e.Gerant)
            .WithMany()
            .HasForeignKey(e => e.GerantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ReservationApp.Models;

public class Reservation
{
    public int Id { get; set; }

    public string ClientId { get; set; } = string.Empty;
    public IdentityUser? Client { get; set; }

    public int RessourceId { get; set; }
    public Ressource? Ressource { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateDebut { get; set; }

    [DataType(DataType.Date)]
    public DateTime DateFin { get; set; }

    public StatutReservation Statut { get; set; }
        = StatutReservation.EnAttente;

    public decimal PrixTotal { get; set; }

    // Plusieurs séances peuvent appartenir à une réservation
    public List<Seance> Seances { get; set; } = new();
}

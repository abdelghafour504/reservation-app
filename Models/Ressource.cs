
using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Models;

public class Ressource
{
    public int Id { get; set; }

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Range(1, 50)]
    public int Capacite { get; set; } = 2;

    // Tarification des hôtels et Riads
    [Range(0, 100000)]
    public decimal PrixParNuit { get; set; }

    // Tarification des salles de sport
    [Range(0, 100000)]
    public decimal PrixParSeance { get; set; }

    // Liste des réservations liées à cette ressource
    public List<Reservation> Reservations { get; set; } = new();
}

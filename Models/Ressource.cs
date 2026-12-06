using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Models;

public class Ressource   // chambre, suite, salle, cours...
{
    public int Id { get; set; }

    public int EtablissementId { get; set; }
    public Etablissement? Etablissement { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Range(1, 50)]
    public int Capacite { get; set; } = 2;

    [Range(0, 100000)]
    public decimal PrixParNuit { get; set; }

    public List<Reservation> Reservations { get; set; } = new();
}
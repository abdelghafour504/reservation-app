
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace ReservationApp.Models;

public class Seance
{
    public int Id { get; set; }

    // Réservation associée
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }

    // Date de la séance
    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    // Horaire de la séance
    [DataType(DataType.Time)]
    public TimeSpan HeureDebut { get; set; }

    [DataType(DataType.Time)]
    public TimeSpan HeureFin { get; set; }
}

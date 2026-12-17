
using System.ComponentModel.DataAnnotations;

namespace ReservationApp.ViewModels;

public class CreateReservationViewModel
{
    [Required(ErrorMessage = "Veuillez choisir une ressource.")]
    public int RessourceId { get; set; }

    // Utilisées pour les hôtels et les Riads
    public DateTime? DateDebut { get; set; }
    public DateTime? DateFin { get; set; }

    // Utilisées pour les salles de sport
    public List<SeanceInputModel> Seances { get; set; } = new()
    {
        new SeanceInputModel()
    };
}

public class SeanceInputModel
{
    [Required(ErrorMessage = "La date de la séance est obligatoire.")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "L'heure de début est obligatoire.")]
    public TimeSpan? HeureDebut { get; set; }

    [Required(ErrorMessage = "L'heure de fin est obligatoire.")]
    public TimeSpan? HeureFin { get; set; }
}

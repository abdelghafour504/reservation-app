using ReservationApp.Models;

namespace ReservationApp.ViewModels;

public class AdminDashboardViewModel
{
    public int NbClients { get; set; }
    public int NbGerants { get; set; }
    public int NbEtablissements { get; set; }
    public int NbRessources { get; set; }
    public int NbReservations { get; set; }
    public int NbEnAttente { get; set; }
    public int NbConfirmees { get; set; }
    public int NbAnnulees { get; set; }
    public decimal RevenusConfirmes { get; set; }
    public List<Reservation> DernieresReservations { get; set; } = new();
}

public class UtilisateurViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int NbEtablissements { get; set; }
    public int NbReservations { get; set; }
}
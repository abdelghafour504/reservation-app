using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ReservationApp.Models;

public class Etablissement
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    public TypeEtablissement Type { get; set; }

    [Required, StringLength(60)]
    public string Ville { get; set; } = "Marrakech";

    [StringLength(1000)]
    public string? Description { get; set; }

    public string? PhotoUrl { get; set; }

    // Le gérant = un utilisateur Identity
    public string GerantId { get; set; } = string.Empty;
    public IdentityUser? Gerant { get; set; }

    public List<Ressource> Ressources { get; set; } = new();
}
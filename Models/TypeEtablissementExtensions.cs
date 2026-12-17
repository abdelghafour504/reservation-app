namespace ReservationApp.Models;

// Libellés lisibles pour l'affichage (sans modifier l'enum ni la base de données)
public static class TypeEtablissementExtensions
{
    public static string Libelle(this TypeEtablissement type) => type switch
    {
        TypeEtablissement.Riad => "Riad",
        TypeEtablissement.Hotel => "Hôtel",
        TypeEtablissement.SalleSport => "Salle de sport",
        _ => type.ToString()
    };
}
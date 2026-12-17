
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[Authorize(Roles = "Gerant,Admin")]
public class GestionReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public GestionReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Afficher les réservations à gérer
    public async Task<IActionResult> Index()
    {
        var query = _context.Reservations
            .Include(r => r.Client)
            .Include(r => r.Ressource)
                .ThenInclude(r => r!.Etablissement)
            .Include(r => r.Seances)
            .AsQueryable();

        // Le gérant voit uniquement les réservations
        // concernant ses propres établissements.
        if (!User.IsInRole("Admin"))
        {
            var gerantId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            query = query.Where(r =>
                r.Ressource!.Etablissement!.GerantId == gerantId);
        }

        var reservations = await query
            .OrderByDescending(r => r.DateDebut)
            .ToListAsync();

        return View(reservations);
    }

    // Confirmer une réservation
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmer(int id)
    {
        var reservation = await _context.Reservations
            .Include(r => r.Ressource)
                .ThenInclude(r => r!.Etablissement)
            .Include(r => r.Seances)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null)
        {
            return NotFound();
        }

        // Vérifier que le gérant possède cet établissement.
        if (!User.IsInRole("Admin"))
        {
            var gerantId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (reservation.Ressource?.Etablissement?.GerantId
                != gerantId)
            {
                return Forbid();
            }
        }

        // Seules les réservations en attente peuvent être confirmées.
        if (reservation.Statut != StatutReservation.EnAttente)
        {
            TempData["Error"] =
                "Cette réservation ne peut pas être confirmée.";

            return RedirectToAction(nameof(Index));
        }

        var ressource = reservation.Ressource;

        if (ressource == null || ressource.Etablissement == null)
        {
            TempData["Error"] =
                "La ressource ou son établissement est introuvable.";

            return RedirectToAction(nameof(Index));
        }

        // Vérification selon le type d'établissement.
        if (ressource.Etablissement.Type == TypeEtablissement.SalleSport)
        {
            // Vérifier que la réservation contient des séances.
            if (reservation.Seances == null ||
                reservation.Seances.Count == 0)
            {
                TempData["Error"] =
                    "Cette réservation ne contient aucune séance.";

                return RedirectToAction(nameof(Index));
            }

            // Récupérer les identifiants des réservations actives
            // pour cette ressource, sauf la réservation actuelle.
            var reservationsActivesIds = await _context.Reservations
                .Where(r =>
                    r.Id != reservation.Id &&
                    r.RessourceId == ressource.Id &&
                    r.Statut != StatutReservation.Annulee)
                .Select(r => r.Id)
                .ToListAsync();

            // Récupérer les séances en base, puis comparer les horaires
            // en mémoire pour éviter l'erreur de traduction SQLite/TimeSpan.
            var seancesExistantes = await _context.Seances
                .Where(s => reservationsActivesIds.Contains(s.ReservationId))
                .ToListAsync();

            foreach (var seance in reservation.Seances)
            {
                int placesOccupees = seancesExistantes.Count(s =>
                    s.Date.Date == seance.Date.Date &&
                    s.HeureDebut < seance.HeureFin &&
                    s.HeureFin > seance.HeureDebut);

                if (placesOccupees >= ressource.Capacite)
                {
                    TempData["Error"] =
                        $"Impossible de confirmer : le créneau du " +
                        $"{seance.Date:dd/MM/yyyy}, de " +
                        $"{seance.HeureDebut:hh\\:mm} à " +
                        $"{seance.HeureFin:hh\\:mm} est complet.";

                    return RedirectToAction(nameof(Index));
                }
            }
        }
        else
        {
            // Vérifier la disponibilité d'un hôtel ou d'un Riad.
            bool indisponible = await _context.Reservations
                .AnyAsync(r =>
                    r.Id != reservation.Id &&
                    r.RessourceId == ressource.Id &&
                    r.Statut != StatutReservation.Annulee &&
                    r.DateDebut < reservation.DateFin &&
                    r.DateFin > reservation.DateDebut);

            if (indisponible)
            {
                TempData["Error"] =
                    "Impossible de confirmer : cette ressource " +
                    "est déjà réservée pour ces dates.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Toutes les vérifications sont réussies.
        reservation.Statut = StatutReservation.Confirmee;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "La réservation a été confirmée avec succès.";

        return RedirectToAction(nameof(Index));
    }
}

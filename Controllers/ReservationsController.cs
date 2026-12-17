
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;
using ReservationApp.ViewModels;

namespace ReservationApp.Controllers;

[Authorize(Roles = "Client")]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Afficher les réservations du client
    public async Task<IActionResult> Index()
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var reservations = await _context.Reservations
            .Include(r => r.Ressource)
                .ThenInclude(r => r!.Etablissement)
            .Include(r => r.Seances)
            .Where(r => r.ClientId == clientId)
            .OrderByDescending(r => r.DateDebut)
            .ToListAsync();

        return View(reservations);
    }

    // GET : formulaire de réservation (la ressource peut être présélectionnée)
    [HttpGet]
    public async Task<IActionResult> Create(int? ressourceId)
    {
        await ChargerRessources();

        return View(new CreateReservationViewModel
        {
            RessourceId = ressourceId ?? 0
        });
    }

    // POST : créer une réservation
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReservationViewModel model)
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var ressource = await _context.Ressources
            .Include(r => r.Etablissement)
            .FirstOrDefaultAsync(r => r.Id == model.RessourceId);

        // Hôtel / Riad : les séances ne sont pas utilisées, on ignore
        // leurs erreurs de validation (la séance vide par défaut du ViewModel).
        if (ressource?.Etablissement != null &&
            ressource.Etablissement.Type != TypeEtablissement.SalleSport)
        {
            foreach (var key in ModelState.Keys
                         .Where(k => k.StartsWith("Seances")).ToList())
            {
                ModelState.Remove(key);
            }
        }

        if (ressource == null)
        {
            ModelState.AddModelError(
                nameof(model.RessourceId),
                "La ressource sélectionnée n'existe pas.");
        }
        else if (ressource.Etablissement == null)
        {
            ModelState.AddModelError(
                "",
                "L'établissement de cette ressource est introuvable.");
        }
        else if (ressource.Etablissement.Type == TypeEtablissement.SalleSport)
        {
            await ValiderSeances(model, ressource);
        }
        else
        {
            ValiderDatesHotel(model);

            if (model.DateDebut.HasValue &&
                model.DateFin.HasValue &&
                model.DateFin.Value.Date > model.DateDebut.Value.Date)
            {
                bool indisponible = await _context.Reservations.AnyAsync(r =>
                    r.RessourceId == ressource.Id &&
                    r.Statut != StatutReservation.Annulee &&
                    r.DateDebut < model.DateFin.Value.Date &&
                    r.DateFin > model.DateDebut.Value.Date);

                if (indisponible)
                {
                    ModelState.AddModelError(
                        "",
                        "Cette ressource est déjà réservée pour ces dates.");
                }
            }
        }

        if (!ModelState.IsValid || ressource == null ||
            ressource.Etablissement == null)
        {
            await ChargerRessources();
            return View(model);
        }

        var reservation = new Reservation
        {
            ClientId = clientId!,
            RessourceId = ressource.Id,
            Statut = StatutReservation.EnAttente
        };

        if (ressource.Etablissement.Type == TypeEtablissement.SalleSport)
        {
            var seances = model.Seances.Select(s => new Seance
            {
                Date = s.Date!.Value.Date,
                HeureDebut = s.HeureDebut!.Value,
                HeureFin = s.HeureFin!.Value
            }).ToList();

            reservation.Seances = seances;
            reservation.DateDebut = seances.Min(s => s.Date);
            reservation.DateFin = seances.Max(s => s.Date);
            reservation.PrixTotal = ressource.PrixParSeance * seances.Count;
        }
        else
        {
            reservation.DateDebut = model.DateDebut!.Value.Date;
            reservation.DateFin = model.DateFin!.Value.Date;

            int nombreNuits =
                (reservation.DateFin - reservation.DateDebut).Days;

            reservation.PrixTotal =
                ressource.PrixParNuit * nombreNuits;
        }

        _context.Reservations.Add(reservation);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Votre réservation a été créée avec succès.";

        return RedirectToAction(nameof(Index));
    }

    // Valider les dates d'une réservation hôtelière
    private void ValiderDatesHotel(CreateReservationViewModel model)
    {
        if (!model.DateDebut.HasValue || !model.DateFin.HasValue)
        {
            ModelState.AddModelError(
                "",
                "Les dates de début et de fin sont obligatoires.");

            return;
        }

        if (model.DateDebut.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                "",
                "La date de début ne peut pas être dans le passé.");
        }

        if (model.DateFin.Value.Date <= model.DateDebut.Value.Date)
        {
            ModelState.AddModelError(
                "",
                "La date de fin doit être après la date de début.");
        }
    }

    // Valider les séances sportives
    private async Task ValiderSeances(
        CreateReservationViewModel model,
        Ressource ressource)
    {
        if (model.Seances == null || model.Seances.Count == 0)
        {
            ModelState.AddModelError("", "Ajoutez au moins une séance.");
            return;
        }

        // Vérifier les champs obligatoires et les horaires.
        foreach (var seance in model.Seances)
        {
            if (!seance.Date.HasValue ||
                !seance.HeureDebut.HasValue ||
                !seance.HeureFin.HasValue)
            {
                ModelState.AddModelError(
                    "",
                    "Toutes les informations des séances sont obligatoires.");

                continue;
            }

            if (seance.Date.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    "",
                    "Une séance ne peut pas être programmée dans le passé.");
            }

            if (seance.HeureFin.Value <= seance.HeureDebut.Value)
            {
                ModelState.AddModelError(
                    "",
                    "L'heure de fin doit être après l'heure de début.");
            }

            if (seance.Date.Value.Date == DateTime.Today &&
                seance.HeureDebut.Value <= DateTime.Now.TimeOfDay)
            {
                ModelState.AddModelError(
                    "",
                    "L'heure de début doit être dans le futur.");
            }
        }

        if (!ModelState.IsValid)
            return;

        // Empêcher les séances qui se chevauchent
        // dans une même réservation.
        for (int i = 0; i < model.Seances.Count; i++)
        {
            for (int j = i + 1; j < model.Seances.Count; j++)
            {
                var a = model.Seances[i];
                var b = model.Seances[j];

                if (a.Date!.Value.Date == b.Date!.Value.Date &&
                    a.HeureDebut!.Value < b.HeureFin!.Value &&
                    a.HeureFin!.Value > b.HeureDebut!.Value)
                {
                    ModelState.AddModelError(
                        "",
                        "Deux séances de votre réservation se chevauchent.");
                }
            }
        }

        if (!ModelState.IsValid)
            return;

        // Récupérer les identifiants des réservations actives.
        var reservationsActivesIds = await _context.Reservations
            .Where(r =>
                r.RessourceId == ressource.Id &&
                r.Statut != StatutReservation.Annulee)
            .Select(r => r.Id)
            .ToListAsync();

        // Vérifier la capacité de chaque séance.
        foreach (var seance in model.Seances)
        {
            // Récupérer les séances de la même date.
            // La comparaison des horaires se fait ensuite en C#.
            var seancesExistantes = await _context.Seances
                .Where(s =>
                    reservationsActivesIds.Contains(s.ReservationId) &&
                    s.Date == seance.Date!.Value.Date)
                .ToListAsync();

            int placesOccupees = seancesExistantes.Count(s =>
                s.HeureDebut < seance.HeureFin!.Value &&
                s.HeureFin > seance.HeureDebut!.Value);

            if (placesOccupees >= ressource.Capacite)
            {
                ModelState.AddModelError(
                    "",
                    $"Le créneau du {seance.Date.Value:dd/MM/yyyy}, " +
                    $"de {seance.HeureDebut.Value:hh\\:mm} " +
                    $"à {seance.HeureFin.Value:hh\\:mm} est complet.");
            }
        }
    }

    // Afficher les détails d'une réservation
    public async Task<IActionResult> Details(int id)
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var reservation = await _context.Reservations
            .Include(r => r.Ressource)
                .ThenInclude(r => r!.Etablissement)
            .Include(r => r.Seances)
            .FirstOrDefaultAsync(r =>
                r.Id == id && r.ClientId == clientId);

        if (reservation == null)
            return NotFound();

        return View(reservation);
    }

    // Annuler uniquement une réservation en attente
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var reservation = await _context.Reservations
            .FirstOrDefaultAsync(r =>
                r.Id == id && r.ClientId == clientId);

        if (reservation == null)
            return NotFound();

        if (reservation.Statut != StatutReservation.EnAttente)
        {
            TempData["Error"] =
                "Vous pouvez uniquement annuler une réservation en attente.";

            return RedirectToAction(nameof(Index));
        }

        reservation.Statut = StatutReservation.Annulee;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Votre réservation a été annulée.";

        return RedirectToAction(nameof(Index));
    }

    // Charger les ressources pour le formulaire
    private async Task ChargerRessources()
    {
        ViewBag.Ressources = await _context.Ressources
            .Include(r => r.Etablissement)
            .OrderBy(r => r.Nom)
            .ToListAsync();
    }
}

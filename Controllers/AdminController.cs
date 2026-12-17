using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;
using ReservationApp.ViewModels;

namespace ReservationApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Tableau de bord
    public async Task<IActionResult> Index()
    {
        // La somme est faite en C# (SQLite gère mal SUM sur decimal)
        var montantsConfirmes = await _context.Reservations
            .Where(r => r.Statut == StatutReservation.Confirmee)
            .Select(r => r.PrixTotal)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            NbClients = (await _userManager.GetUsersInRoleAsync(Roles.Client)).Count,
            NbGerants = (await _userManager.GetUsersInRoleAsync(Roles.Gerant)).Count,
            NbEtablissements = await _context.Etablissements.CountAsync(),
            NbRessources = await _context.Ressources.CountAsync(),
            NbReservations = await _context.Reservations.CountAsync(),
            NbEnAttente = await _context.Reservations.CountAsync(r => r.Statut == StatutReservation.EnAttente),
            NbConfirmees = await _context.Reservations.CountAsync(r => r.Statut == StatutReservation.Confirmee),
            NbAnnulees = await _context.Reservations.CountAsync(r => r.Statut == StatutReservation.Annulee),
            RevenusConfirmes = montantsConfirmes.Sum(),
            DernieresReservations = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.Client)
                .Include(r => r.Ressource)
                    .ThenInclude(r => r!.Etablissement)
                .OrderByDescending(r => r.Id)
                .Take(8)
                .ToListAsync()
        };

        return View(vm);
    }

    // Liste des utilisateurs et de leur rôle
    public async Task<IActionResult> Utilisateurs()
    {
        var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();

        var etabParGerant = await _context.Etablissements
            .GroupBy(e => e.GerantId)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N);

        var resParClient = await _context.Reservations
            .GroupBy(r => r.ClientId)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N);

        var liste = new List<UtilisateurViewModel>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            liste.Add(new UtilisateurViewModel
            {
                Id = u.Id,
                Email = u.Email ?? u.UserName ?? "",
                Role = roles.FirstOrDefault() ?? "Aucun",
                NbEtablissements = etabParGerant.GetValueOrDefault(u.Id),
                NbReservations = resParClient.GetValueOrDefault(u.Id)
            });
        }

        return View(liste);
    }

    // Passer un utilisateur de Client à Gérant (ou l'inverse)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerRole(string id, string role)
    {
        if (role != Roles.Client && role != Roles.Gerant)
            return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound();

        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Erreur"] = "Vous ne pouvez pas modifier votre propre rôle.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        if (await _userManager.IsInRoleAsync(user, Roles.Admin))
        {
            TempData["Erreur"] = "Le rôle d'un administrateur ne peut pas être modifié.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        // Un gérant qui possède des établissements ne peut pas redevenir client
        if (role == Roles.Client &&
            await _context.Etablissements.AnyAsync(e => e.GerantId == user.Id))
        {
            TempData["Erreur"] = "Ce gérant possède des établissements : impossible de le repasser en client.";
            return RedirectToAction(nameof(Utilisateurs));
        }

        var rolesActuels = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, rolesActuels);
        await _userManager.AddToRoleAsync(user, role);

        TempData["Succes"] = $"{user.Email} est maintenant {(role == Roles.Gerant ? "gérant" : "client")}.";
        return RedirectToAction(nameof(Utilisateurs));
    }
}
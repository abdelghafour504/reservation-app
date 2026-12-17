using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[Authorize(Roles = $"{Roles.Gerant},{Roles.Admin}")]
public class EtablissementsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EtablissementsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string UserId => _userManager.GetUserId(User)!;

    // Admin : tout. Gérant : seulement les siens.
    private IQueryable<Etablissement> MesEtablissements()
    {
        IQueryable<Etablissement> q = _context.Etablissements;
        if (!User.IsInRole(Roles.Admin))
            q = q.Where(e => e.GerantId == UserId);
        return q;
    }

    public async Task<IActionResult> Index()
        => View(await MesEtablissements().OrderBy(e => e.Nom).ToListAsync());

    public IActionResult Create() => View(new Etablissement());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Nom,Type,Ville,Description,PhotoUrl")] Etablissement etablissement)
    {
        etablissement.GerantId = UserId;               // le gérant = utilisateur connecté
        ModelState.Remove(nameof(Etablissement.GerantId));

        if (!ModelState.IsValid) return View(etablissement);

        _context.Add(etablissement);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var etab = await MesEtablissements().FirstOrDefaultAsync(e => e.Id == id);
        return etab == null ? NotFound() : View(etab);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var etab = await MesEtablissements().FirstOrDefaultAsync(e => e.Id == id);
        if (etab == null) return NotFound();

        // Liste blanche des champs modifiables (GerantId reste inchangé)
        if (await TryUpdateModelAsync(etab, "",
                x => x.Nom, x => x.Type, x => x.Ville, x => x.Description, x => x.PhotoUrl))
        {
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(etab);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var etab = await MesEtablissements().FirstOrDefaultAsync(e => e.Id == id);
        if (etab == null) return NotFound();

        bool aDesReservations = await _context.Reservations
            .AnyAsync(r => r.Ressource!.EtablissementId == id);
        if (aDesReservations)
        {
            TempData["Erreur"] = "Suppression impossible : cet établissement a des réservations.";
            return RedirectToAction(nameof(Index));
        }

        _context.Etablissements.Remove(etab);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
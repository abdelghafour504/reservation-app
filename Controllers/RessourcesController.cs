using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[Authorize(Roles = $"{Roles.Gerant},{Roles.Admin}")]
public class RessourcesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public RessourcesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string UserId => _userManager.GetUserId(User)!;

    // Retourne l'établissement seulement s'il appartient au gérant (ou si admin)
    private async Task<Etablissement?> TrouverEtablissementAsync(int id)
    {
        IQueryable<Etablissement> q = _context.Etablissements;
        if (!User.IsInRole(Roles.Admin))
            q = q.Where(e => e.GerantId == UserId);
        return await q.FirstOrDefaultAsync(e => e.Id == id);
    }

    private async Task<Ressource?> TrouverRessourceAsync(int id)
    {
        var r = await _context.Ressources.FindAsync(id);
        if (r == null) return null;
        return await TrouverEtablissementAsync(r.EtablissementId) == null ? null : r;
    }

    public async Task<IActionResult> Index(int etablissementId)
    {
        var etab = await TrouverEtablissementAsync(etablissementId);
        if (etab == null) return NotFound();

        ViewBag.Etablissement = etab;
        var liste = await _context.Ressources
            .Where(r => r.EtablissementId == etablissementId)
            .OrderBy(r => r.Nom).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Create(int etablissementId)
    {
        var etab = await TrouverEtablissementAsync(etablissementId);
        if (etab == null) return NotFound();

        ViewBag.Etablissement = etab;
        return View(new Ressource { EtablissementId = etablissementId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int etablissementId,
        [Bind("Nom,Capacite,PrixParNuit,PrixParSeance")] Ressource ressource)
    {
        var etab = await TrouverEtablissementAsync(etablissementId);
        if (etab == null) return NotFound();

        ressource.EtablissementId = etablissementId;
        if (!ModelState.IsValid)
        {
            ViewBag.Etablissement = etab;
            return View(ressource);
        }

        _context.Add(ressource);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { etablissementId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var r = await TrouverRessourceAsync(id);
        if (r == null) return NotFound();

        ViewBag.Etablissement = await _context.Etablissements.FindAsync(r.EtablissementId);
        return View(r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection _)
    {
        var r = await TrouverRessourceAsync(id);
        if (r == null) return NotFound();

        if (await TryUpdateModelAsync(r, "", x => x.Nom, x => x.Capacite, x => x.PrixParNuit, x => x.PrixParSeance))
        {
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { etablissementId = r.EtablissementId });
        }
        ViewBag.Etablissement = await _context.Etablissements.FindAsync(r.EtablissementId);
        return View(r);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await TrouverRessourceAsync(id);
        if (r == null) return NotFound();

        if (await _context.Reservations.AnyAsync(x => x.RessourceId == id))
            TempData["Erreur"] = "Suppression impossible : cette ressource a des réservations.";
        else
        {
            _context.Ressources.Remove(r);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index), new { etablissementId = r.EtablissementId });
    }
}
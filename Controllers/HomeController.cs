using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

// Pages publiques : accessibles sans connexion
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Accueil : liste des établissements + recherche (mot-clé, ville, type)
    public async Task<IActionResult> Index(string? q, string? ville, TypeEtablissement? type)
    {
        IQueryable<Etablissement> query = _context.Etablissements
            .AsNoTracking()
            .Include(e => e.Ressources);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var motif = $"%{q.Trim()}%";
            query = query.Where(e =>
                EF.Functions.Like(e.Nom, motif) ||
                (e.Description != null && EF.Functions.Like(e.Description, motif)) ||
                e.Ressources.Any(r => EF.Functions.Like(r.Nom, motif)));
        }

        if (!string.IsNullOrWhiteSpace(ville))
        {
            var motifVille = $"%{ville.Trim()}%";
            query = query.Where(e => EF.Functions.Like(e.Ville, motifVille));
        }

        if (type.HasValue)
            query = query.Where(e => e.Type == type.Value);

        // Valeurs renvoyées au formulaire de recherche
        ViewBag.Q = q ?? "";
        ViewBag.Ville = ville ?? "";
        ViewBag.Type = type?.ToString() ?? "";

        var liste = await query.OrderBy(e => e.Nom).ToListAsync();
        return View(liste);
    }

    // Fiche détaillée d'un établissement avec ses ressources
    public async Task<IActionResult> Details(int id)
    {
        var etablissement = await _context.Etablissements
            .AsNoTracking()
            .Include(e => e.Ressources)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (etablissement == null)
            return NotFound();

        return View(etablissement);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")] // Seul l'admin peut accéder
    public class DashboardController : Controller
    {
        private readonly ParapharmacieContext _context;

        public DashboardController(ParapharmacieContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Récupérer les alertes de stock
            var produitsRupture = await _context.Produits
                .Include(p => p.Categorie)
                .Where(p => p.QuantiteEnStock == 0)
                .OrderBy(p => p.Nom)
                .ToListAsync();

            var produitsStockFaible = await _context.Produits
                .Include(p => p.Categorie)
                .Where(p => p.QuantiteEnStock > 0 && p.QuantiteEnStock < 5)
                .OrderBy(p => p.QuantiteEnStock)
                .ToListAsync();

            ViewBag.ProduitsRupture = produitsRupture;
            ViewBag.ProduitsStockFaible = produitsStockFaible;
            ViewBag.TotalAlertes = produitsRupture.Count + produitsStockFaible.Count;

            return View();
        }

        // API pour récupérer le nombre d'alertes (utilisé par la navbar)
        [HttpGet]
        public async Task<IActionResult> GetAlertesCount()
        {
            var rupture = await _context.Produits.CountAsync(p => p.QuantiteEnStock == 0);
            var faible = await _context.Produits.CountAsync(p => p.QuantiteEnStock > 0 && p.QuantiteEnStock < 5);
            
            return Json(new { rupture, faible, total = rupture + faible });
        }
    }
}

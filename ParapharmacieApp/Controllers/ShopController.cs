using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    public class ShopController : Controller
    {
        private readonly ParapharmacieContext _context;

        public ShopController(ParapharmacieContext context)
        {
            _context = context;
        }

        // PAGE PRODUITS CLIENT
        public async Task<IActionResult> Index()
        {
            var produits = await _context.Produits
                .Include(p => p.Categorie)
                .ToListAsync();

            return View(produits);
        }
    }
}

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ParapharmacieApp.Models;
using ParapharmacieApp.Services;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ParapharmacieContext _context;
        private readonly IPromotionService _promotionService;

        public HomeController(ILogger<HomeController> logger, ParapharmacieContext context, IPromotionService promotionService)
        {
            _logger = logger;
            _context = context;
            _promotionService = promotionService;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, bool? promo)
        {
            var query = _context.Produits.Include(p => p.Categorie).AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategorieId == categoryId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(p => p.Nom.ToLower().Contains(searchLower)
                    || (p.Categorie != null && p.Categorie.Nom.ToLower().Contains(searchLower)));
            }

            var produits = query.OrderByDescending(p => p.Id).ToList();
            var categories = _context.Categories.OrderBy(c => c.Nom).ToList();
            
            // Récupérer les promotions actives
            var promotions = await _promotionService.GetPromotionsActivesAsync();
            
            // Filtrer par produits en promo si demandé
            if (promo == true)
            {
                produits = produits.Where(p => promotions.ContainsKey(p.Id)).ToList();
            }

            // Compter les produits en promo
            var nbProduitsEnPromo = produits.Count(p => promotions.ContainsKey(p.Id));

            ViewBag.Categories = categories;
            ViewBag.SelectedCategory = categoryId;
            ViewBag.Search = search;
            ViewBag.Promotions = promotions;
            ViewBag.NbProduitsEnPromo = nbProduitsEnPromo;
            ViewBag.FilterPromo = promo;
            
            return View(produits);
        }

        // GET: Home/ProduitDetails/5
        public async Task<IActionResult> ProduitDetails(int? id)
        {
            if (id == null)
                return NotFound();

            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (produit == null)
                return NotFound();

            // Vérifier si le produit est en promotion
            var promoInfo = await _promotionService.GetPromotionPourProduitAsync(id.Value);
            ViewBag.PromoInfo = promoInfo;

            // Produits similaires (même catégorie)
            var produitsSimilaires = await _context.Produits
                .Include(p => p.Categorie)
                .Where(p => p.CategorieId == produit.CategorieId && p.Id != produit.Id)
                .Take(4)
                .ToListAsync();

            // Récupérer les promos pour les produits similaires
            var promotions = await _promotionService.GetPromotionsActivesAsync();
            ViewBag.Promotions = promotions;

            ViewBag.ProduitsSimilaires = produitsSimilaires;
            ViewBag.IsAuthenticated = User.Identity?.IsAuthenticated ?? false;

            return View(produit);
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
}

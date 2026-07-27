using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PromotionsController : Controller
    {
        private readonly ParapharmacieContext _context;

        public PromotionsController(ParapharmacieContext context)
        {
            _context = context;
        }

        // GET: Promotions
        public async Task<IActionResult> Index(string? filter, string? search)
        {
            var query = _context.Promotions
                .Include(p => p.PromotionProduits)
                    .ThenInclude(pp => pp.Produit)
                .Include(p => p.PromotionCategories)
                    .ThenInclude(pc => pc.Categorie)
                .AsQueryable();

            // Filtrer par statut
            if (filter == "actives")
            {
                query = query.Where(p => p.EstActive && DateTime.Now >= p.DateDebut && DateTime.Now <= p.DateFin);
            }
            else if (filter == "avenir")
            {
                query = query.Where(p => DateTime.Now < p.DateDebut);
            }
            else if (filter == "expirees")
            {
                query = query.Where(p => DateTime.Now > p.DateFin);
            }
            else if (filter == "inactives")
            {
                query = query.Where(p => !p.EstActive);
            }

            // Recherche
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(p => p.Nom.ToLower().Contains(searchLower) 
                    || (p.CodePromo != null && p.CodePromo.ToLower().Contains(searchLower)));
            }

            var promotions = await query.OrderByDescending(p => p.DateCreation).ToListAsync();

            // Statistiques
            var allPromos = await _context.Promotions.ToListAsync();
            ViewBag.TotalPromotions = allPromos.Count;
            ViewBag.PromosActives = allPromos.Count(p => p.EstValide);
            ViewBag.PromosAvenir = allPromos.Count(p => DateTime.Now < p.DateDebut);
            ViewBag.PromosExpirees = allPromos.Count(p => DateTime.Now > p.DateFin);

            ViewBag.Filter = filter;
            ViewBag.Search = search;

            return View(promotions);
        }

        // GET: Promotions/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Produits = await _context.Produits
                .Include(p => p.Categorie)
                .OrderBy(p => p.Nom)
                .ToListAsync();
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
            return View();
        }

        // POST: Promotions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Promotion promotion, int[]? produitIds, int[]? categorieIds)
        {
            if (ModelState.IsValid)
            {
                // Validation des dates
                if (promotion.DateFin < promotion.DateDebut)
                {
                    ModelState.AddModelError("DateFin", "La date de fin doit être après la date de début");
                    await PrepareViewData();
                    return View(promotion);
                }

                _context.Promotions.Add(promotion);
                await _context.SaveChangesAsync();

                // Ajouter les produits concernés
                if (produitIds != null && produitIds.Any())
                {
                    foreach (var produitId in produitIds)
                    {
                        _context.PromotionProduits.Add(new PromotionProduit
                        {
                            PromotionId = promotion.Id,
                            ProduitId = produitId
                        });
                    }
                }

                // Ajouter les catégories concernées
                if (categorieIds != null && categorieIds.Any())
                {
                    foreach (var categorieId in categorieIds)
                    {
                        _context.PromotionCategories.Add(new PromotionCategorie
                        {
                            PromotionId = promotion.Id,
                            CategorieId = categorieId
                        });
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Promotion \"{promotion.Nom}\" créée avec succès !";
                return RedirectToAction(nameof(Index));
            }

            await PrepareViewData();
            return View(promotion);
        }

        // GET: Promotions/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits)
                .Include(p => p.PromotionCategories)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (promotion == null)
                return NotFound();

            await PrepareViewData();
            ViewBag.SelectedProduits = promotion.PromotionProduits.Select(pp => pp.ProduitId).ToList();
            ViewBag.SelectedCategories = promotion.PromotionCategories.Select(pc => pc.CategorieId).ToList();

            return View(promotion);
        }

        // POST: Promotions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Promotion promotion, int[]? produitIds, int[]? categorieIds)
        {
            if (id != promotion.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                if (promotion.DateFin < promotion.DateDebut)
                {
                    ModelState.AddModelError("DateFin", "La date de fin doit être après la date de début");
                    await PrepareViewData();
                    return View(promotion);
                }

                try
                {
                    _context.Update(promotion);

                    // Supprimer les anciennes associations
                    var oldProduits = await _context.PromotionProduits.Where(pp => pp.PromotionId == id).ToListAsync();
                    _context.PromotionProduits.RemoveRange(oldProduits);

                    var oldCategories = await _context.PromotionCategories.Where(pc => pc.PromotionId == id).ToListAsync();
                    _context.PromotionCategories.RemoveRange(oldCategories);

                    // Ajouter les nouvelles associations
                    if (produitIds != null && produitIds.Any())
                    {
                        foreach (var produitId in produitIds)
                        {
                            _context.PromotionProduits.Add(new PromotionProduit
                            {
                                PromotionId = promotion.Id,
                                ProduitId = produitId
                            });
                        }
                    }

                    if (categorieIds != null && categorieIds.Any())
                    {
                        foreach (var categorieId in categorieIds)
                        {
                            _context.PromotionCategories.Add(new PromotionCategorie
                            {
                                PromotionId = promotion.Id,
                                CategorieId = categorieId
                            });
                        }
                    }

                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Promotion \"{promotion.Nom}\" modifiée avec succès !";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PromotionExists(promotion.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }

            await PrepareViewData();
            return View(promotion);
        }

        // GET: Promotions/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits)
                    .ThenInclude(pp => pp.Produit)
                        .ThenInclude(pr => pr.Categorie)
                .Include(p => p.PromotionCategories)
                    .ThenInclude(pc => pc.Categorie)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (promotion == null)
                return NotFound();

            return View(promotion);
        }

        // GET: Promotions/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits)
                .Include(p => p.PromotionCategories)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (promotion == null)
                return NotFound();

            return View(promotion);
        }

        // POST: Promotions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var promotion = await _context.Promotions
                .Include(p => p.PromotionProduits)
                .Include(p => p.PromotionCategories)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (promotion != null)
            {
                _context.PromotionProduits.RemoveRange(promotion.PromotionProduits);
                _context.PromotionCategories.RemoveRange(promotion.PromotionCategories);
                _context.Promotions.Remove(promotion);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Promotion \"{promotion.Nom}\" supprimée avec succès !";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Promotions/ToggleActive/5
        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var promotion = await _context.Promotions.FindAsync(id);
            if (promotion == null)
                return Json(new { success = false, message = "Promotion introuvable" });

            promotion.EstActive = !promotion.EstActive;
            await _context.SaveChangesAsync();

            return Json(new { 
                success = true, 
                estActive = promotion.EstActive,
                message = promotion.EstActive ? "Promotion activée" : "Promotion désactivée"
            });
        }

        // GET: Promotions/VerifierCode (API pour vérifier un code promo)
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> VerifierCode(string code, decimal montant)
        {
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { valide = false, message = "Code promo requis" });

            var promotion = await _context.Promotions
                .FirstOrDefaultAsync(p => p.CodePromo != null 
                    && p.CodePromo.ToLower() == code.ToLower() 
                    && p.EstActive);

            if (promotion == null)
                return Json(new { valide = false, message = "Code promo invalide" });

            if (!promotion.EstValide)
                return Json(new { valide = false, message = $"Code promo {promotion.StatutTexte.ToLower()}" });

            if (promotion.MontantMinimum.HasValue && montant < promotion.MontantMinimum.Value)
                return Json(new { 
                    valide = false, 
                    message = $"Montant minimum requis : {promotion.MontantMinimum.Value:N2} MAD" 
                });

            decimal reduction = promotion.TypeReduction == TypeReduction.Pourcentage
                ? montant * promotion.Valeur / 100
                : promotion.Valeur;

            return Json(new { 
                valide = true, 
                promotion = promotion.Nom,
                typeReduction = promotion.TypeReduction.ToString(),
                valeur = promotion.Valeur,
                reduction = reduction,
                nouveauTotal = montant - reduction
            });
        }

        private async Task PrepareViewData()
        {
            ViewBag.Produits = await _context.Produits
                .Include(p => p.Categorie)
                .OrderBy(p => p.Nom)
                .ToListAsync();
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
        }

        private bool PromotionExists(int id)
        {
            return _context.Promotions.Any(e => e.Id == id);
        }
    }
}

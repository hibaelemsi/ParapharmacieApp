using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;
using Microsoft.AspNetCore.Authorization;
using System.Globalization;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")] // 🔐 SEUL L’ADMIN PEUT FAIRE LE CRUD
    public class ProduitsController : Controller
    {
        private readonly ParapharmacieContext _context;
        private readonly IWebHostEnvironment _env;

        public ProduitsController(ParapharmacieContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Produits
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            int pageSize = 10; // Nombre de produits par page
            
            var query = _context.Produits.Include(p => p.Categorie).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(p => p.Nom.ToLower().Contains(searchLower)
                    || (p.Categorie != null && p.Categorie.Nom.ToLower().Contains(searchLower)));
            }
            
            // Compter le total pour la pagination
            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            
            // Appliquer la pagination
            var produits = await query
                .OrderByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            
            return View(produits);
        }

        // GET: Produits/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (produit == null)
                return NotFound();

            return View(produit);
        }

        // GET: Produits/Create
        public IActionResult Create()
        {
            ViewData["CategorieId"] = new SelectList(_context.Categories, "Id", "Nom");
            return View();
        }

        // POST: Produits/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(Produit produit, IFormFile ImageFile, string Prix)
		{
			// Convertir le prix (accepter virgule ou point)
			if (!string.IsNullOrEmpty(Prix))
			{
				string prixNormalise = Prix.Replace(",", ".");
				if (decimal.TryParse(prixNormalise, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal prixDecimal))
				{
					produit.Prix = prixDecimal;
				}
				else
				{
					ModelState.AddModelError("Prix", "Le prix n'est pas valide. Utilisez le format 99.99 ou 99,99");
				}
			}

			// Génération automatique d'une référence unique
			string prefix = "PRD-";
			int nextId = (_context.Produits.Any() ? _context.Produits.Max(p => p.Id) + 1 : 1);
			produit.Reference = prefix + nextId.ToString("D5"); // ex: PRD-00001

			// Stock initialisé à 0 par défaut (géré via la page Gestion des Stocks)
			produit.QuantiteEnStock = 0;

			// Validation : catégorie obligatoire
			if (produit.CategorieId == null)
			{
				ModelState.AddModelError("CategorieId", "Veuillez sélectionner une catégorie.");
			}

            if (ModelState.IsValid)
            {
                // 📸 Upload Image
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    string uploadFolder = Path.Combine(_env.WebRootPath, "images");
                    Directory.CreateDirectory(uploadFolder);

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                    string filePath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await ImageFile.CopyToAsync(stream);
                    }

                    produit.ImagePath = "/images/" + fileName;
                }

                _context.Add(produit);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CategorieId"] = new SelectList(_context.Categories, "Id", "Nom", produit.CategorieId);
            return View(produit);
        }

        // GET: Produits/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return NotFound();

            ViewData["CategorieId"] = new SelectList(_context.Categories, "Id", "Nom", produit.CategorieId);
            return View(produit);
        }

        // POST: Produits/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Produit produit, IFormFile? ImageFile, string Prix, string? ancienneImage)
        {
            if (id != produit.Id)
                return NotFound();

            // Convertir le prix (accepter virgule ou point)
            if (!string.IsNullOrEmpty(Prix))
            {
                string prixNormalise = Prix.Replace(",", ".");
                if (decimal.TryParse(prixNormalise, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal prixDecimal))
                {
                    produit.Prix = prixDecimal;
                }
                else
                {
                    ModelState.AddModelError("Prix", "Le prix n'est pas valide. Utilisez le format 99.99 ou 99,99");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // 📸 Nouvelle image ?
                    if (ImageFile != null && ImageFile.Length > 0)
                    {
                        // Supprimer l'ancienne image si elle existe
                        if (!string.IsNullOrEmpty(ancienneImage))
                        {
                            string oldPath = Path.Combine(_env.WebRootPath, ancienneImage.TrimStart('/'));
                            if (System.IO.File.Exists(oldPath))
                                System.IO.File.Delete(oldPath);
                        }

                        string uploadFolder = Path.Combine(_env.WebRootPath, "images");
                        Directory.CreateDirectory(uploadFolder);

                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                        string filePath = Path.Combine(uploadFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await ImageFile.CopyToAsync(stream);
                        }

                        produit.ImagePath = "/images/" + fileName;
                    }
                    else
                    {
                        // Conserver l'ancienne image si aucune nouvelle n'est uploadée
                        produit.ImagePath = ancienneImage;
                    }

                    _context.Update(produit);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProduitExists(produit.Id))
                        return NotFound();
                    else
                        throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["CategorieId"] = new SelectList(_context.Categories, "Id", "Nom", produit.CategorieId);
            return View(produit);
        }

        // GET: Produits/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var produit = await _context.Produits
                .Include(p => p.Categorie)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (produit == null)
                return NotFound();

            return View(produit);
        }

        // POST: Produits/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var produit = await _context.Produits
                .Include(p => p.DetailsCommandeClients)
                .Include(p => p.DetailsCommandeFournisseurs)
                .Include(p => p.DetailsVentes)
                .Include(p => p.PanierItems)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (produit == null)
            {
                TempData["Error"] = "Produit introuvable.";
                return RedirectToAction(nameof(Index));
            }

            // Vérifier si le produit est utilisé dans des commandes
            bool estUtilise = produit.DetailsCommandeClients.Any() 
                           || produit.DetailsCommandeFournisseurs.Any() 
                           || produit.DetailsVentes.Any();

            if (estUtilise)
            {
                TempData["Error"] = $"Impossible de supprimer le produit \"{produit.Nom}\" car il est utilisé dans des commandes ou des ventes. Vous pouvez le désactiver en mettant son stock à 0.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Supprimer les éléments du panier liés à ce produit
                if (produit.PanierItems.Any())
                {
                    _context.PanierItems.RemoveRange(produit.PanierItems);
                }

                // 🗑 Supprimer l'image si elle existe
                if (!string.IsNullOrEmpty(produit.ImagePath))
                {
                    string imagePath = Path.Combine(_env.WebRootPath, produit.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(imagePath))
                        System.IO.File.Delete(imagePath);
                }

                _context.Produits.Remove(produit);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Le produit \"{produit.Nom}\" a été supprimé avec succès.";
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = $"Erreur lors de la suppression : {ex.InnerException?.Message ?? ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ProduitExists(int id)
        {
            return _context.Produits.Any(e => e.Id == id);
        }

        // ===== GESTION DES STOCKS =====

        // GET: Produits/Stock
        public async Task<IActionResult> Stock(string? filter, string? search, int? categoryId, int page = 1)
        {
            int pageSize = 10; // Nombre de produits par page
            
            var query = _context.Produits.Include(p => p.Categorie).AsQueryable();

            // Recherche par nom ou référence
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(p => p.Nom.ToLower().Contains(searchLower)
                    || (p.Reference != null && p.Reference.ToLower().Contains(searchLower)));
            }

            // Filtrer par catégorie
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategorieId == categoryId.Value);
            }

            // Filtrer par niveau de stock
            if (filter == "rupture")
                query = query.Where(p => p.QuantiteEnStock == 0);
            else if (filter == "faible")
                query = query.Where(p => p.QuantiteEnStock > 0 && p.QuantiteEnStock < 5);
            else if (filter == "ok")
                query = query.Where(p => p.QuantiteEnStock >= 5);

            // Compter le total pour la pagination
            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            
            // Appliquer la pagination
            var produits = await query
                .OrderBy(p => p.QuantiteEnStock)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Statistiques pour le dashboard
            var allProduits = await _context.Produits.ToListAsync();
            ViewBag.TotalProduits = allProduits.Count;
            ViewBag.Rupture = allProduits.Count(p => p.QuantiteEnStock == 0);
            ViewBag.StockFaible = allProduits.Count(p => p.QuantiteEnStock > 0 && p.QuantiteEnStock < 5);
            ViewBag.StockOk = allProduits.Count(p => p.QuantiteEnStock >= 5);
            ViewBag.Filter = filter;
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(produits);
        }

        // POST: Produits/UpdateStock (AJAX)
        [HttpPost]
        public async Task<IActionResult> UpdateStock(int id, int quantite)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return Json(new { success = false, message = "Produit introuvable" });

            if (quantite < 0)
                return Json(new { success = false, message = "La quantité ne peut pas être négative" });

            produit.QuantiteEnStock = quantite;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Stock mis à jour", newQuantity = quantite });
        }

        // POST: Produits/AjusterStock (Ajouter ou retirer du stock)
        [HttpPost]
        public async Task<IActionResult> AjusterStock(int id, int ajustement)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
                return Json(new { success = false, message = "Produit introuvable" });

            int newQuantity = produit.QuantiteEnStock + ajustement;
            if (newQuantity < 0)
                return Json(new { success = false, message = "Stock insuffisant pour cette opération" });

            produit.QuantiteEnStock = newQuantity;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Stock ajusté", newQuantity = newQuantity });
        }
    }
}

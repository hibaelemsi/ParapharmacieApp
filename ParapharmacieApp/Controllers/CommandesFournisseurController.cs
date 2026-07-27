using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CommandesFournisseurController : Controller
    {
        private readonly ParapharmacieContext _context;

        public CommandesFournisseurController(ParapharmacieContext context)
        {
            _context = context;
        }

        // GET: CommandesFournisseur
        public async Task<IActionResult> Index(string? statut, int? fournisseurId, int page = 1)
        {
            int pageSize = 10;
            
            var query = _context.CommandesFournisseurs
                .Include(c => c.Fournisseur)
                .Include(c => c.DetailsCommandeFournisseurs)
                    .ThenInclude(d => d.Produit)
                .AsQueryable();

            // Filtrer par statut
            if (!string.IsNullOrWhiteSpace(statut))
            {
                query = query.Where(c => c.Statut == statut);
            }

            // Filtrer par fournisseur
            if (fournisseurId.HasValue)
            {
                query = query.Where(c => c.FournisseurId == fournisseurId.Value);
            }

            // Compter pour pagination
            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var commandes = await query
                .OrderByDescending(c => c.DateCommande)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Statistiques
            var allCommandes = await _context.CommandesFournisseurs.ToListAsync();
            ViewBag.TotalCommandes = allCommandes.Count;
            ViewBag.EnAttente = allCommandes.Count(c => c.Statut == "En attente");
            ViewBag.Livrees = allCommandes.Count(c => c.Statut == "Livrée");
            ViewBag.Annulees = allCommandes.Count(c => c.Statut == "Annulée");

            ViewBag.Statut = statut;
            ViewBag.FournisseurId = fournisseurId;
            ViewBag.Fournisseurs = await _context.Fournisseurs.OrderBy(f => f.Nom).ToListAsync();
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(commandes);
        }

        // GET: CommandesFournisseur/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var commande = await _context.CommandesFournisseurs
                .Include(c => c.Fournisseur)
                .Include(c => c.DetailsCommandeFournisseurs)
                    .ThenInclude(d => d.Produit)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (commande == null)
                return NotFound();

            return View(commande);
        }

        // GET: CommandesFournisseur/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Fournisseurs = new SelectList(await _context.Fournisseurs.OrderBy(f => f.Nom).ToListAsync(), "Id", "Nom");
            ViewBag.Produits = await _context.Produits.Include(p => p.Categorie).OrderBy(p => p.Nom).ToListAsync();
            return View();
        }

        // POST: CommandesFournisseur/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int fournisseurId, int[] produitIds, int[] quantites, decimal[] prixAchats)
        {
            if (fournisseurId == 0)
            {
                TempData["Error"] = "Veuillez sélectionner un fournisseur.";
                return RedirectToAction(nameof(Create));
            }

            if (produitIds == null || produitIds.Length == 0)
            {
                TempData["Error"] = "Veuillez ajouter au moins un produit à la commande.";
                return RedirectToAction(nameof(Create));
            }

            // Créer la commande
            var commande = new CommandesFournisseur
            {
                FournisseurId = fournisseurId,
                DateCommande = DateTime.Now,
                Statut = "En attente"
            };

            _context.CommandesFournisseurs.Add(commande);
            await _context.SaveChangesAsync();

            // Ajouter les détails de la commande
            for (int i = 0; i < produitIds.Length; i++)
            {
                if (quantites[i] > 0)
                {
                    var detail = new DetailsCommandeFournisseur
                    {
                        CommandeId = commande.Id,
                        ProduitId = produitIds[i],
                        QuantiteCommandee = quantites[i],
                        PrixAchat = prixAchats[i]
                    };
                    _context.DetailsCommandeFournisseurs.Add(detail);
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Commande #{commande.Id} créée avec succès !";
            return RedirectToAction(nameof(Index));
        }

        // POST: CommandesFournisseur/UpdateStatut
        [HttpPost]
        public async Task<IActionResult> UpdateStatut(int id, string statut)
        {
            var commande = await _context.CommandesFournisseurs
                .Include(c => c.DetailsCommandeFournisseurs)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (commande == null)
                return Json(new { success = false, message = "Commande introuvable" });

            string ancienStatut = commande.Statut;
            commande.Statut = statut;

            // Si la commande est livrée, mettre à jour le stock des produits
            if (statut == "Livrée" && ancienStatut != "Livrée")
            {
                foreach (var detail in commande.DetailsCommandeFournisseurs)
                {
                    var produit = await _context.Produits.FindAsync(detail.ProduitId);
                    if (produit != null)
                    {
                        produit.QuantiteEnStock += detail.QuantiteCommandee;
                    }
                }
            }
            // Si on annule une commande déjà livrée, retirer du stock
            else if (statut == "Annulée" && ancienStatut == "Livrée")
            {
                foreach (var detail in commande.DetailsCommandeFournisseurs)
                {
                    var produit = await _context.Produits.FindAsync(detail.ProduitId);
                    if (produit != null)
                    {
                        produit.QuantiteEnStock = Math.Max(0, produit.QuantiteEnStock - detail.QuantiteCommandee);
                    }
                }
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = $"Statut mis à jour : {statut}" });
        }

        // GET: CommandesFournisseur/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var commande = await _context.CommandesFournisseurs
                .Include(c => c.Fournisseur)
                .Include(c => c.DetailsCommandeFournisseurs)
                    .ThenInclude(d => d.Produit)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (commande == null)
                return NotFound();

            return View(commande);
        }

        // POST: CommandesFournisseur/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var commande = await _context.CommandesFournisseurs
                .Include(c => c.DetailsCommandeFournisseurs)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (commande != null)
            {
                // Supprimer les détails d'abord
                _context.DetailsCommandeFournisseurs.RemoveRange(commande.DetailsCommandeFournisseurs);
                _context.CommandesFournisseurs.Remove(commande);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Commande supprimée avec succès !";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

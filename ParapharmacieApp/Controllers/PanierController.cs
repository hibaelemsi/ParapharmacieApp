using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    public class PanierController : Controller
    {
        private readonly ParapharmacieContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PanierController(ParapharmacieContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Récupérer ou créer le client lié à l'utilisateur connecté
        private async Task<Client?> GetOrCreateClientAsync()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
                return null;

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            // Chercher un client avec cet email
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.Email == user.Email);
            
            if (client == null)
            {
                // Créer un nouveau client
                client = new Client
                {
                    Nom = user.Email ?? "Client",
                    Email = user.Email,
                    PointsFidelite = 0
                };
                _context.Clients.Add(client);
                await _context.SaveChangesAsync();
            }

            return client;
        }

        // Récupérer ou créer le panier du client
        private async Task<Panier?> GetOrCreatePanierAsync(Client client)
        {
            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                        .ThenInclude(pr => pr.Categorie)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null)
            {
                panier = new Panier
                {
                    ClientId = client.Id,
                    DateCreation = DateTime.Now,
                    MontantTotal = 0
                };
                _context.Paniers.Add(panier);
                await _context.SaveChangesAsync();
            }

            return panier;
        }

        // GET: Panier
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Login", "Account", new { area = "Identity" });

            var panier = await GetOrCreatePanierAsync(client);
            
            // Calculer le total
            if (panier != null)
            {
                panier.MontantTotal = panier.PanierItems.Sum(pi => pi.Quantite * (pi.PrixUnit ?? pi.Produit.Prix));
                await _context.SaveChangesAsync();
            }

            return View(panier);
        }

        // POST: Panier/Ajouter
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Ajouter(int produitId, int quantite = 1)
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return Json(new { success = false, message = "Veuillez vous connecter" });

            var produit = await _context.Produits.FindAsync(produitId);
            if (produit == null)
                return Json(new { success = false, message = "Produit introuvable" });

            if (produit.QuantiteEnStock < quantite)
                return Json(new { success = false, message = "Stock insuffisant" });

            var panier = await GetOrCreatePanierAsync(client);
            if (panier == null)
                return Json(new { success = false, message = "Erreur panier" });

            // Vérifier si le produit est déjà dans le panier
            var itemExistant = await _context.PanierItems
                .FirstOrDefaultAsync(pi => pi.PanierId == panier.Id && pi.ProduitId == produitId);

            if (itemExistant != null)
            {
                // Mettre à jour la quantité
                if (produit.QuantiteEnStock < itemExistant.Quantite + quantite)
                    return Json(new { success = false, message = "Stock insuffisant" });
                    
                itemExistant.Quantite += quantite;
            }
            else
            {
                // Ajouter un nouvel item
                var newItem = new PanierItem
                {
                    PanierId = panier.Id,
                    ProduitId = produitId,
                    Quantite = quantite,
                    PrixUnit = produit.Prix
                };
                _context.PanierItems.Add(newItem);
            }

            // Mettre à jour le total
            await _context.SaveChangesAsync();
            
            var totalItems = await _context.PanierItems
                .Where(pi => pi.PanierId == panier.Id)
                .SumAsync(pi => pi.Quantite);

            return Json(new { 
                success = true, 
                message = "Produit ajouté au panier", 
                totalItems = totalItems,
                produitNom = produit.Nom
            });
        }

        // POST: Panier/ModifierQuantite
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ModifierQuantite(int itemId, int quantite)
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return Json(new { success = false, message = "Non connecté" });

            var item = await _context.PanierItems
                .Include(pi => pi.Panier)
                .Include(pi => pi.Produit)
                .FirstOrDefaultAsync(pi => pi.Id == itemId && pi.Panier.ClientId == client.Id);

            if (item == null)
                return Json(new { success = false, message = "Article introuvable" });

            if (quantite <= 0)
            {
                _context.PanierItems.Remove(item);
            }
            else
            {
                if (item.Produit.QuantiteEnStock < quantite)
                    return Json(new { success = false, message = "Stock insuffisant" });
                    
                item.Quantite = quantite;
            }

            await _context.SaveChangesAsync();

            // Recalculer le total
            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.Id == item.PanierId);

            var total = panier?.PanierItems.Sum(pi => pi.Quantite * (pi.PrixUnit ?? pi.Produit.Prix)) ?? 0;
            var totalItems = panier?.PanierItems.Sum(pi => pi.Quantite) ?? 0;

            return Json(new { 
                success = true, 
                total = total,
                totalItems = totalItems,
                sousTotal = quantite * (item.PrixUnit ?? item.Produit.Prix)
            });
        }

        // POST: Panier/Supprimer
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Supprimer(int itemId)
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return Json(new { success = false, message = "Non connecté" });

            var item = await _context.PanierItems
                .Include(pi => pi.Panier)
                .FirstOrDefaultAsync(pi => pi.Id == itemId && pi.Panier.ClientId == client.Id);

            if (item == null)
                return Json(new { success = false, message = "Article introuvable" });

            int panierId = item.PanierId;
            _context.PanierItems.Remove(item);
            await _context.SaveChangesAsync();

            // Recalculer
            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.Id == panierId);

            var total = panier?.PanierItems.Sum(pi => pi.Quantite * (pi.PrixUnit ?? pi.Produit.Prix)) ?? 0;
            var totalItems = panier?.PanierItems.Sum(pi => pi.Quantite) ?? 0;

            return Json(new { success = true, total = total, totalItems = totalItems });
        }

        // POST: Panier/Vider
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Vider()
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Index");

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier != null)
            {
                _context.PanierItems.RemoveRange(panier.PanierItems);
                panier.MontantTotal = 0;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Panier vidé";
            return RedirectToAction("Index");
        }

        // GET: Panier/Count (API pour le badge)
        [HttpGet]
        public async Task<IActionResult> Count()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
                return Json(new { count = 0 });

            var client = await GetOrCreateClientAsync();
            if (client == null)
                return Json(new { count = 0 });

            var count = await _context.PanierItems
                .Include(pi => pi.Panier)
                .Where(pi => pi.Panier.ClientId == client.Id)
                .SumAsync(pi => pi.Quantite);

            return Json(new { count = count });
        }

        // GET: Panier/Checkout
        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Login", "Account", new { area = "Identity" });

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Votre panier est vide";
                return RedirectToAction("Index");
            }

            // Vérifier le stock
            foreach (var item in panier.PanierItems)
            {
                if (item.Produit.QuantiteEnStock < item.Quantite)
                {
                    TempData["Error"] = $"Stock insuffisant pour {item.Produit.Nom}";
                    return RedirectToAction("Index");
                }
            }

            ViewBag.Client = client;
            return View(panier);
        }

        // POST: Panier/PasserCommande
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PasserCommande(string nom, string adresseLivraison, string telephone)
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Index");

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Votre panier est vide";
                return RedirectToAction("Index");
            }

            // Mettre à jour les infos client
            if (!string.IsNullOrEmpty(nom))
                client.Nom = nom;
            if (!string.IsNullOrEmpty(adresseLivraison))
                client.Adresse = adresseLivraison;
            if (!string.IsNullOrEmpty(telephone))
                client.Telephone = telephone;

            // Créer la commande client
            var commande = new CommandesClient
            {
                ClientId = client.Id,
                DateCommande = DateTime.Now,
                Statut = "En attente"
            };
            _context.CommandesClients.Add(commande);
            await _context.SaveChangesAsync();

            decimal totalCommande = 0;

            // Ajouter les détails et mettre à jour le stock
            foreach (var item in panier.PanierItems)
            {
                var detail = new DetailsCommandeClient
                {
                    CommandeId = commande.Id,
                    ProduitId = item.ProduitId,
                    Quantite = item.Quantite,
                    PrixUnit = item.PrixUnit ?? item.Produit.Prix,
                    Remise = 0
                };
                _context.DetailsCommandeClients.Add(detail);

                // Déduire du stock
                item.Produit.QuantiteEnStock -= item.Quantite;
                totalCommande += item.Quantite * (item.PrixUnit ?? item.Produit.Prix);
            }

            // Ajouter des points de fidélité (1 point par 10 MAD)
            client.PointsFidelite = (client.PointsFidelite ?? 0) + (int)(totalCommande / 10);

            // Vider le panier
            _context.PanierItems.RemoveRange(panier.PanierItems);
            panier.MontantTotal = 0;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Commande #{commande.Id} passée avec succès ! Vous avez gagné {(int)(totalCommande / 10)} points de fidélité.";
            return RedirectToAction("MesCommandes");
        }

        // GET: Panier/MesCommandes
        [Authorize]
        public async Task<IActionResult> MesCommandes()
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Login", "Account", new { area = "Identity" });

            var commandes = await _context.CommandesClients
                .Include(c => c.DetailsCommandeClients)
                    .ThenInclude(d => d.Produit)
                .Where(c => c.ClientId == client.Id)
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();

            ViewBag.Client = client;
            return View(commandes);
        }

        // GET: Panier/CommandeDetails/5
        [Authorize]
        public async Task<IActionResult> CommandeDetails(int id)
        {
            var client = await GetOrCreateClientAsync();
            if (client == null)
                return RedirectToAction("Login", "Account", new { area = "Identity" });

            var commande = await _context.CommandesClients
                .Include(c => c.DetailsCommandeClients)
                    .ThenInclude(d => d.Produit)
                        .ThenInclude(p => p.Categorie)
                .FirstOrDefaultAsync(c => c.Id == id && c.ClientId == client.Id);

            if (commande == null)
                return NotFound();

            ViewBag.Client = client;
            return View(commande);
        }
    }
}

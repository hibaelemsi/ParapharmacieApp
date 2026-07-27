using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;
using ParapharmacieApp.Services;
using Stripe;
using Stripe.Checkout;

namespace ParapharmacieApp.Controllers
{
    [Authorize]
    public class PaiementController : Controller
    {
        private readonly ParapharmacieContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly IFactureService _factureService;

        public PaiementController(ParapharmacieContext context, UserManager<IdentityUser> userManager, IConfiguration configuration, IEmailService emailService, IFactureService factureService)
        {
            _context = context;
            _userManager = userManager;
            _configuration = configuration;
            _emailService = emailService;
            _factureService = factureService;
        }

        private async Task<Client?> GetClientAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;
            return await _context.Clients.FirstOrDefaultAsync(c => c.Email == user.Email);
        }

        // POST: Paiement/CreerSessionStripe
        [HttpPost]
        public async Task<IActionResult> CreerSessionStripe(string nom, string adresseLivraison, string telephone)
        {
            var client = await GetClientAsync();
            if (client == null)
                return RedirectToAction("Index", "Panier");

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Votre panier est vide";
                return RedirectToAction("Index", "Panier");
            }

            // Sauvegarder les infos de livraison en session
            HttpContext.Session.SetString("Nom", nom ?? "");
            HttpContext.Session.SetString("AdresseLivraison", adresseLivraison ?? "");
            HttpContext.Session.SetString("Telephone", telephone ?? "");

            // Vérifier si mode simulation activé
            bool modeSimulation = _configuration.GetValue<bool>("Stripe:ModeSimulation");
            
            if (modeSimulation)
            {
                // Mode simulation - rediriger vers la page de simulation
                return RedirectToAction("Simulation");
            }

            // Mode réel Stripe
            try
            {
                StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];

                var domain = $"{Request.Scheme}://{Request.Host}";

                // Créer les items pour Stripe
                var lineItems = new List<SessionLineItemOptions>();
                foreach (var item in panier.PanierItems)
                {
                    lineItems.Add(new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)((item.PrixUnit ?? item.Produit.Prix) * 100), // En centimes
                            Currency = "mad",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = item.Produit.Nom,
                                Description = item.Produit.Description ?? item.Produit.Categorie?.Nom,
                            },
                        },
                        Quantity = item.Quantite,
                    });
                }

                // Créer la session Stripe Checkout
                var options = new SessionCreateOptions
                {
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = lineItems,
                    Mode = "payment",
                    SuccessUrl = $"{domain}/Paiement/Succes?session_id={{CHECKOUT_SESSION_ID}}",
                    CancelUrl = $"{domain}/Paiement/Annule",
                    CustomerEmail = client.Email,
                    Metadata = new Dictionary<string, string>
                    {
                        { "ClientId", client.Id.ToString() },
                        { "PanierId", panier.Id.ToString() }
                    }
                };

                var service = new SessionService();
                Session session = await service.CreateAsync(options);

                return Redirect(session.Url);
            }
            catch (StripeException ex)
            {
                TempData["Error"] = $"Erreur Stripe: {ex.Message}. Activez le mode simulation ou configurez vos clés Stripe.";
                return RedirectToAction("Checkout", "Panier");
            }
        }

        // GET: Paiement/Simulation - Page de simulation de paiement
        public async Task<IActionResult> Simulation()
        {
            var client = await GetClientAsync();
            if (client == null)
                return RedirectToAction("Index", "Panier");

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Votre panier est vide";
                return RedirectToAction("Index", "Panier");
            }

            var total = panier.PanierItems.Sum(i => i.Quantite * (i.PrixUnit ?? i.Produit.Prix));
            ViewBag.Total = total;
            ViewBag.Items = panier.PanierItems.ToList();

            return View();
        }

        // POST: Paiement/SimulerPaiement - Simuler un paiement réussi
        [HttpPost]
        public async Task<IActionResult> SimulerPaiement(string numeroCarte)
        {
            var client = await GetClientAsync();
            if (client == null)
                return RedirectToAction("Index", "Panier");

            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == client.Id);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Votre panier est vide";
                return RedirectToAction("Index", "Panier");
            }

            // Simuler différents scénarios selon le numéro de carte
            string carteNettoyee = numeroCarte?.Replace(" ", "") ?? "";
            
            if (carteNettoyee == "4000000000000002")
            {
                TempData["Error"] = "Carte refusée (simulation)";
                return RedirectToAction("Simulation");
            }
            
            if (carteNettoyee == "4000000000009995")
            {
                TempData["Error"] = "Fonds insuffisants (simulation)";
                return RedirectToAction("Simulation");
            }

            // Récupérer les infos de livraison
            var nom = HttpContext.Session.GetString("Nom");
            var adresseLivraison = HttpContext.Session.GetString("AdresseLivraison");
            var telephone = HttpContext.Session.GetString("Telephone");

            // Mettre à jour les infos client
            if (!string.IsNullOrEmpty(nom))
                client.Nom = nom;
            if (!string.IsNullOrEmpty(adresseLivraison))
                client.Adresse = adresseLivraison;
            if (!string.IsNullOrEmpty(telephone))
                client.Telephone = telephone;

            // Créer la commande
            var commande = new CommandesClient
            {
                ClientId = client.Id,
                DateCommande = DateTime.Now,
                Statut = "Payée"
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

            // Ajouter des points de fidélité
            client.PointsFidelite = (client.PointsFidelite ?? 0) + (int)(totalCommande / 10);

            // Vider le panier
            _context.PanierItems.RemoveRange(panier.PanierItems);
            panier.MontantTotal = 0;

            await _context.SaveChangesAsync();

            // Récupérer les détails avec les produits pour l'email
            var detailsAvecProduits = await _context.DetailsCommandeClients
                .Include(d => d.Produit)
                .Where(d => d.CommandeId == commande.Id)
                .ToListAsync();

            // Envoyer l'email de confirmation
            await _emailService.EnvoyerConfirmationCommandeAsync(client, commande, detailsAvecProduits, totalCommande);

            // Générer la facture PDF
            var facturePdf = _factureService.GenererFacturePdf(commande, client, detailsAvecProduits, totalCommande);
            var facturePath = _factureService.SauvegarderFacture(facturePdf, commande.Id);

            // Nettoyer la session
            HttpContext.Session.Remove("Nom");
            HttpContext.Session.Remove("AdresseLivraison");
            HttpContext.Session.Remove("Telephone");

            TempData["Success"] = $"Paiement simulé réussi ! Commande #{commande.Id} confirmée. Vous avez gagné {(int)(totalCommande / 10)} points de fidélité.";
            TempData["PaiementReussi"] = true;
            TempData["CommandeId"] = commande.Id;
            TempData["MontantPaye"] = totalCommande.ToString("N2");
            TempData["FacturePath"] = facturePath;

            return RedirectToAction("Confirmation");
        }

        // GET: Paiement/Succes
        public async Task<IActionResult> Succes(string session_id)
        {
            if (string.IsNullOrEmpty(session_id))
                return RedirectToAction("Index", "Panier");

            StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];

            var service = new SessionService();
            Session session;

            try
            {
                session = await service.GetAsync(session_id);
            }
            catch
            {
                TempData["Error"] = "Session de paiement invalide";
                return RedirectToAction("Index", "Panier");
            }

            if (session.PaymentStatus != "paid")
            {
                TempData["Error"] = "Le paiement n'a pas été effectué";
                return RedirectToAction("Index", "Panier");
            }

            // Récupérer le client
            var clientId = int.Parse(session.Metadata["ClientId"]);
            var client = await _context.Clients.FindAsync(clientId);

            if (client == null)
                return RedirectToAction("Index", "Panier");

            // Récupérer le panier
            var panier = await _context.Paniers
                .Include(p => p.PanierItems)
                    .ThenInclude(pi => pi.Produit)
                .FirstOrDefaultAsync(p => p.ClientId == clientId);

            if (panier == null || !panier.PanierItems.Any())
            {
                TempData["Error"] = "Panier vide ou déjà traité";
                return RedirectToAction("MesCommandes", "Panier");
            }

            // Récupérer les infos de livraison
            var nom = HttpContext.Session.GetString("Nom");
            var adresseLivraison = HttpContext.Session.GetString("AdresseLivraison");
            var telephone = HttpContext.Session.GetString("Telephone");

            // Mettre à jour les infos client
            if (!string.IsNullOrEmpty(nom))
                client.Nom = nom;
            if (!string.IsNullOrEmpty(adresseLivraison))
                client.Adresse = adresseLivraison;
            if (!string.IsNullOrEmpty(telephone))
                client.Telephone = telephone;

            // Créer la commande
            var commande = new CommandesClient
            {
                ClientId = client.Id,
                DateCommande = DateTime.Now,
                Statut = "Payée" // Statut spécial pour paiement carte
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

            // Récupérer les détails avec les produits pour l'email
            var detailsAvecProduits = await _context.DetailsCommandeClients
                .Include(d => d.Produit)
                .Where(d => d.CommandeId == commande.Id)
                .ToListAsync();

            // Envoyer l'email de confirmation
            await _emailService.EnvoyerConfirmationCommandeAsync(client, commande, detailsAvecProduits, totalCommande);

            // Générer la facture PDF
            var facturePdf = _factureService.GenererFacturePdf(commande, client, detailsAvecProduits, totalCommande);
            var facturePath = _factureService.SauvegarderFacture(facturePdf, commande.Id);

            // Nettoyer la session
            HttpContext.Session.Remove("Nom");
            HttpContext.Session.Remove("AdresseLivraison");
            HttpContext.Session.Remove("Telephone");

            TempData["Success"] = $"Paiement réussi ! Commande #{commande.Id} confirmée. Vous avez gagné {(int)(totalCommande / 10)} points de fidélité.";
            TempData["PaiementReussi"] = true;
            TempData["CommandeId"] = commande.Id;
            TempData["MontantPaye"] = totalCommande.ToString("N2");
            TempData["FacturePath"] = facturePath;

            return RedirectToAction("Confirmation");
        }

        // GET: Paiement/Annule
        public IActionResult Annule()
        {
            TempData["Error"] = "Le paiement a été annulé";
            return RedirectToAction("Checkout", "Panier");
        }

        // GET: Paiement/Confirmation
        public IActionResult Confirmation()
        {
            if (TempData["PaiementReussi"] == null)
                return RedirectToAction("MesCommandes", "Panier");

            ViewBag.CommandeId = TempData["CommandeId"];
            ViewBag.MontantPaye = TempData["MontantPaye"];
            ViewBag.FacturePath = TempData["FacturePath"];
            TempData.Keep("Success");

            return View();
        }

        // GET: Paiement/Test - Page de test pour les cartes
        public IActionResult Test()
        {
            ViewBag.PublishableKey = _configuration["Stripe:PublishableKey"];
            return View();
        }
    }
}

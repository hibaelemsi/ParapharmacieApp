using ParapharmacieApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Services
{
    public interface IPromotionService
    {
        Task<Dictionary<int, PromotionInfo>> GetPromotionsActivesAsync();
        Task<PromotionInfo?> GetPromotionPourProduitAsync(int produitId);
        decimal CalculerPrixPromo(decimal prixOriginal, Promotion promotion);
    }

    public class PromotionInfo
    {
        public Promotion Promotion { get; set; } = null!;
        public decimal PrixOriginal { get; set; }
        public decimal PrixPromo { get; set; }
        public decimal Reduction { get; set; }
        public int PourcentageReduction { get; set; }
    }

    public class PromotionService : IPromotionService
    {
        private readonly ParapharmacieContext _context;

        public PromotionService(ParapharmacieContext context)
        {
            _context = context;
        }

        public async Task<Dictionary<int, PromotionInfo>> GetPromotionsActivesAsync()
        {
            var now = DateTime.Now;
            var result = new Dictionary<int, PromotionInfo>();

            // Récupérer toutes les promotions actives
            var promotionsActives = await _context.Promotions
                .Include(p => p.PromotionProduits)
                .Include(p => p.PromotionCategories)
                .Where(p => p.EstActive 
                    && p.DateDebut <= now 
                    && p.DateFin >= now
                    && (p.NombreUtilisationsMax == null || p.NombreUtilisations < p.NombreUtilisationsMax))
                .ToListAsync();

            // Récupérer tous les produits
            var produits = await _context.Produits.ToListAsync();

            foreach (var produit in produits)
            {
                // Trouver la meilleure promotion pour ce produit
                Promotion? meilleurePromo = null;
                decimal meilleureReduction = 0;

                foreach (var promo in promotionsActives)
                {
                    bool applicable = false;

                    // Vérifier si la promo s'applique à ce produit spécifiquement
                    if (promo.PromotionProduits.Any(pp => pp.ProduitId == produit.Id))
                    {
                        applicable = true;
                    }
                    // Vérifier si la promo s'applique à la catégorie du produit
                    else if (produit.CategorieId.HasValue && promo.PromotionCategories.Any(pc => pc.CategorieId == produit.CategorieId))
                    {
                        applicable = true;
                    }
                    // Si pas de produits ni catégories spécifiés, la promo s'applique à tous
                    else if (!promo.PromotionProduits.Any() && !promo.PromotionCategories.Any())
                    {
                        applicable = true;
                    }

                    if (applicable)
                    {
                        decimal reduction = promo.TypeReduction == TypeReduction.Pourcentage
                            ? produit.Prix * promo.Valeur / 100
                            : promo.Valeur;

                        if (reduction > meilleureReduction)
                        {
                            meilleureReduction = reduction;
                            meilleurePromo = promo;
                        }
                    }
                }

                if (meilleurePromo != null)
                {
                    var prixPromo = produit.Prix - meilleureReduction;
                    if (prixPromo < 0) prixPromo = 0;

                    result[produit.Id] = new PromotionInfo
                    {
                        Promotion = meilleurePromo,
                        PrixOriginal = produit.Prix,
                        PrixPromo = prixPromo,
                        Reduction = meilleureReduction,
                        PourcentageReduction = meilleurePromo.TypeReduction == TypeReduction.Pourcentage
                            ? (int)meilleurePromo.Valeur
                            : (int)Math.Round(meilleureReduction * 100 / produit.Prix)
                    };
                }
            }

            return result;
        }

        public async Task<PromotionInfo?> GetPromotionPourProduitAsync(int produitId)
        {
            var promotions = await GetPromotionsActivesAsync();
            return promotions.TryGetValue(produitId, out var info) ? info : null;
        }

        public decimal CalculerPrixPromo(decimal prixOriginal, Promotion promotion)
        {
            if (promotion.TypeReduction == TypeReduction.Pourcentage)
            {
                return prixOriginal * (1 - promotion.Valeur / 100);
            }
            else
            {
                var prix = prixOriginal - promotion.Valeur;
                return prix < 0 ? 0 : prix;
            }
        }
    }
}

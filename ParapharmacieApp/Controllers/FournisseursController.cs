using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class FournisseursController : Controller
    {
        private readonly ParapharmacieContext _context;
        private readonly IWebHostEnvironment _env;

        public FournisseursController(ParapharmacieContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Fournisseurs/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var fournisseurs = await _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                    .ThenInclude(c => c.DetailsCommandeFournisseurs)
                .ToListAsync();

            // Statistiques globales
            var totalFournisseurs = fournisseurs.Count;
            var totalCommandes = fournisseurs.Sum(f => f.CommandesFournisseurs.Count);
            var montantTotal = fournisseurs.Sum(f => 
                f.CommandesFournisseurs.Sum(c => 
                    c.DetailsCommandeFournisseurs.Sum(d => d.QuantiteCommandee * d.PrixAchat)));

            // Top 5 fournisseurs par montant
            var topFournisseurs = fournisseurs
                .Select(f => new {
                    Fournisseur = f,
                    NbCommandes = f.CommandesFournisseurs.Count,
                    MontantTotal = f.CommandesFournisseurs.Sum(c => 
                        c.DetailsCommandeFournisseurs.Sum(d => d.QuantiteCommandee * d.PrixAchat)),
                    DerniereCommande = f.CommandesFournisseurs.OrderByDescending(c => c.DateCommande).FirstOrDefault()?.DateCommande
                })
                .OrderByDescending(x => x.MontantTotal)
                .Take(5)
                .ToList();

            // Commandes par mois (6 derniers mois)
            var sixMoisAgo = DateTime.Now.AddMonths(-6);
            var commandesParMois = await _context.CommandesFournisseurs
                .Where(c => c.DateCommande >= sixMoisAgo)
                .GroupBy(c => new { c.DateCommande.Year, c.DateCommande.Month })
                .Select(g => new {
                    Annee = g.Key.Year,
                    Mois = g.Key.Month,
                    NbCommandes = g.Count()
                })
                .OrderBy(x => x.Annee).ThenBy(x => x.Mois)
                .ToListAsync();

            // Commandes en attente
            var commandesEnAttente = await _context.CommandesFournisseurs
                .Include(c => c.Fournisseur)
                .Where(c => c.Statut == "En attente" || c.Statut == "En cours")
                .OrderByDescending(c => c.DateCommande)
                .Take(5)
                .ToListAsync();

            ViewBag.TotalFournisseurs = totalFournisseurs;
            ViewBag.TotalCommandes = totalCommandes;
            ViewBag.MontantTotal = montantTotal;
            ViewBag.TopFournisseurs = topFournisseurs;
            ViewBag.CommandesParMois = commandesParMois;
            ViewBag.CommandesEnAttente = commandesEnAttente;

            return View();
        }

        // GET: Fournisseurs
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(f => f.Nom.ToLower().Contains(searchLower)
                    || (f.Email != null && f.Email.ToLower().Contains(searchLower)));
            }

            var fournisseurs = await query.OrderBy(f => f.Nom).ToListAsync();
            ViewBag.Search = search;
            return View(fournisseurs);
        }

        // GET: Fournisseurs/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Fournisseurs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Fournisseur fournisseur)
        {
            if (ModelState.IsValid)
            {
                _context.Add(fournisseur);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Fournisseur ajouté avec succès !";
                return RedirectToAction(nameof(Index));
            }
            return View(fournisseur);
        }

        // GET: Fournisseurs/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs.FindAsync(id);
            if (fournisseur == null)
                return NotFound();

            return View(fournisseur);
        }

        // POST: Fournisseurs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Fournisseur fournisseur)
        {
            if (id != fournisseur.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(fournisseur);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Fournisseur modifié avec succès !";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FournisseurExists(fournisseur.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(fournisseur);
        }

        // GET: Fournisseurs/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (fournisseur == null)
                return NotFound();

            return View(fournisseur);
        }

        // POST: Fournisseurs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fournisseur = await _context.Fournisseurs.FindAsync(id);
            if (fournisseur != null)
            {
                _context.Fournisseurs.Remove(fournisseur);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Fournisseur supprimé avec succès !";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool FournisseurExists(int id)
        {
            return _context.Fournisseurs.Any(e => e.Id == id);
        }

        // GET: Fournisseurs/ExportExcel
        public async Task<IActionResult> ExportExcel()
        {
            var fournisseurs = await _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                    .ThenInclude(c => c.DetailsCommandeFournisseurs)
                .OrderBy(f => f.Nom)
                .ToListAsync();

            // Créer le contenu CSV (compatible Excel)
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("ID;Nom;Téléphone;Email;Adresse;Nb Commandes;Montant Total (MAD);Dernière Commande");

            foreach (var f in fournisseurs)
            {
                var nbCommandes = f.CommandesFournisseurs.Count;
                var montantTotal = f.CommandesFournisseurs.Sum(c => 
                    c.DetailsCommandeFournisseurs.Sum(d => d.QuantiteCommandee * d.PrixAchat));
                var derniereCommande = f.CommandesFournisseurs
                    .OrderByDescending(c => c.DateCommande)
                    .FirstOrDefault()?.DateCommande;

                csv.AppendLine($"{f.Id};{f.Nom};{f.Telephone ?? ""};{f.Email ?? ""};{f.Adresse ?? ""};{nbCommandes};{montantTotal:N2};{(derniereCommande.HasValue ? derniereCommande.Value.ToString("dd/MM/yyyy") : "Aucune")}");
            }

            var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            return File(bytes, "text/csv", $"Fournisseurs_{DateTime.Now:yyyyMMdd}.csv");
        }

        // GET: Fournisseurs/ExportPdf
        public async Task<IActionResult> ExportPdf()
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var fournisseurs = await _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                    .ThenInclude(c => c.DetailsCommandeFournisseurs)
                .OrderBy(f => f.Nom)
                .ToListAsync();

            // Préparer les données pour le PDF
            var donnees = fournisseurs.Select(f => new FournisseurExportData {
                Fournisseur = f,
                NbCommandes = f.CommandesFournisseurs.Count,
                MontantTotal = f.CommandesFournisseurs.Sum(c => 
                    c.DetailsCommandeFournisseurs.Sum(d => d.QuantiteCommandee * d.PrixAchat)),
                DerniereCommande = f.CommandesFournisseurs
                    .OrderByDescending(c => c.DateCommande)
                    .FirstOrDefault()?.DateCommande
            }).ToList();

            var pdfBytes = GenererPdfFournisseurs(donnees);
            return File(pdfBytes, "application/pdf", $"Fournisseurs_{DateTime.Now:yyyyMMdd}.pdf");
        }

        private byte[] GenererPdfFournisseurs(List<FournisseurExportData> donnees)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // En-tête
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("ParaCare").Bold().FontSize(24).FontColor(Colors.Pink.Medium);
                            col.Item().Text("Liste des Fournisseurs").FontSize(16).FontColor(Colors.Grey.Darken1);
                        });
                        row.RelativeItem().AlignRight().Column(col =>
                        {
                            col.Item().Text($"Date: {DateTime.Now:dd/MM/yyyy}").FontSize(10);
                            col.Item().Text($"Total: {donnees.Count} fournisseur(s)").FontSize(10);
                        });
                    });

                    // Contenu - Tableau
                    page.Content().PaddingVertical(20).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2); // Nom
                            columns.RelativeColumn(1.5f); // Téléphone
                            columns.RelativeColumn(2); // Email
                            columns.RelativeColumn(2.5f); // Adresse
                            columns.RelativeColumn(1); // Nb Commandes
                            columns.RelativeColumn(1.5f); // Montant
                            columns.RelativeColumn(1.5f); // Dernière commande
                        });

                        // En-tête du tableau
                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).Text("Nom").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).Text("Téléphone").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).Text("Email").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).Text("Adresse").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).AlignCenter().Text("Cmd").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).AlignRight().Text("Montant").Bold().FontColor(Colors.White);
                            header.Cell().Background(Colors.Teal.Medium).Padding(5).Text("Dernière Cmd").Bold().FontColor(Colors.White);
                        });

                        // Lignes
                        foreach (var item in donnees)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Fournisseur.Nom);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Fournisseur.Telephone ?? "-");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Fournisseur.Email ?? "-");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.Fournisseur.Adresse ?? "-");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter().Text(item.NbCommandes.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight().Text($"{item.MontantTotal:N2} MAD");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(item.DerniereCommande?.ToString("dd/MM/yyyy") ?? "Aucune");
                        }
                    });

                    // Pied de page
                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        // GET: Fournisseurs/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var fournisseur = await _context.Fournisseurs
                .Include(f => f.CommandesFournisseurs)
                    .ThenInclude(c => c.DetailsCommandeFournisseurs)
                        .ThenInclude(d => d.Produit)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (fournisseur == null)
                return NotFound();

            // Statistiques du fournisseur
            var nbCommandes = fournisseur.CommandesFournisseurs.Count;
            var montantTotal = fournisseur.CommandesFournisseurs.Sum(c => 
                c.DetailsCommandeFournisseurs.Sum(d => d.QuantiteCommandee * d.PrixAchat));
            var derniereCommande = fournisseur.CommandesFournisseurs
                .OrderByDescending(c => c.DateCommande)
                .FirstOrDefault();

            // Produits les plus commandés
            var produitsCommandes = fournisseur.CommandesFournisseurs
                .SelectMany(c => c.DetailsCommandeFournisseurs)
                .GroupBy(d => d.Produit)
                .Select(g => new {
                    Produit = g.Key,
                    QuantiteTotale = g.Sum(d => d.QuantiteCommandee),
                    MontantTotal = g.Sum(d => d.QuantiteCommandee * d.PrixAchat)
                })
                .OrderByDescending(x => x.QuantiteTotale)
                .Take(10)
                .ToList();

            ViewBag.NbCommandes = nbCommandes;
            ViewBag.MontantTotal = montantTotal;
            ViewBag.DerniereCommande = derniereCommande;
            ViewBag.ProduitsCommandes = produitsCommandes;

            return View(fournisseur);
        }
    }

    // Classe helper pour l'export PDF
    public class FournisseurExportData
    {
        public Fournisseur Fournisseur { get; set; } = null!;
        public int NbCommandes { get; set; }
        public decimal MontantTotal { get; set; }
        public DateTime? DerniereCommande { get; set; }
    }
}

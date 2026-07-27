using ParapharmacieApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ParapharmacieApp.Services
{
    public interface IFactureService
    {
        byte[] GenererFacturePdf(CommandesClient commande, Client client, List<DetailsCommandeClient> details, decimal total);
        string SauvegarderFacture(byte[] pdfBytes, int commandeId);
    }

    public class FactureService : IFactureService
    {
        private readonly IWebHostEnvironment _env;

        public FactureService(IWebHostEnvironment env)
        {
            _env = env;
            // Configuration de la licence QuestPDF (Community = gratuit)
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GenererFacturePdf(CommandesClient commande, Client client, List<DetailsCommandeClient> details, decimal total)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    // En-tête
                    page.Header().Element(c => ComposeHeader(c, commande));

                    // Contenu
                    page.Content().Element(c => ComposeContent(c, commande, client, details, total));

                    // Pied de page
                    page.Footer().Element(ComposeFooter);
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, CommandesClient commande)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("ParaCare").Bold().FontSize(28).FontColor(Colors.Pink.Medium);
                    col.Item().Text("Parapharmacie en ligne").FontSize(12).FontColor(Colors.Grey.Medium);
                    col.Item().PaddingTop(5).Text("Casablanca, Maroc").FontSize(10).FontColor(Colors.Grey.Darken1);
                    col.Item().Text("contact@paracare.ma").FontSize(10).FontColor(Colors.Grey.Darken1);
                });

                row.RelativeItem().Column(col =>
                {
                    col.Item().AlignRight().Text("FACTURE").Bold().FontSize(24).FontColor(Colors.Teal.Medium);
                    col.Item().AlignRight().PaddingTop(5).Text($"N° {commande.Id:D6}").FontSize(14);
                    col.Item().AlignRight().Text($"Date : {commande.DateCommande:dd/MM/yyyy}").FontSize(11);
                    col.Item().AlignRight().Text($"Heure : {commande.DateCommande:HH:mm}").FontSize(11);
                });
            });
        }

        private void ComposeContent(IContainer container, CommandesClient commande, Client client, List<DetailsCommandeClient> details, decimal total)
        {
            container.PaddingVertical(20).Column(col =>
            {
                // Informations client
                col.Item().Element(c => ComposeClientInfo(c, client));

                col.Item().PaddingVertical(10);

                // Statut paiement
                col.Item().Background(Colors.Green.Lighten4).Padding(10).Row(row =>
                {
                    row.RelativeItem().Text("? PAYÉ PAR CARTE BANCAIRE").Bold().FontColor(Colors.Green.Darken2);
                    row.RelativeItem().AlignRight().Text($"Statut : {commande.Statut}").FontColor(Colors.Green.Darken2);
                });

                col.Item().PaddingVertical(15);

                // Tableau des produits
                col.Item().Element(c => ComposeTable(c, details));

                col.Item().PaddingVertical(10);

                // Total
                col.Item().Element(c => ComposeTotal(c, total));

                col.Item().PaddingVertical(20);

                // Informations légales
                col.Item().Element(ComposeLegalInfo);
            });
        }

        private void ComposeClientInfo(IContainer container, Client client)
        {
            container.Background(Colors.Grey.Lighten4).Padding(15).Column(col =>
            {
                col.Item().Text("INFORMATIONS CLIENT").Bold().FontSize(12).FontColor(Colors.Grey.Darken2);
                col.Item().PaddingTop(8);
                col.Item().Text($"Nom : {client.Nom ?? "N/A"}");
                col.Item().Text($"Email : {client.Email ?? "N/A"}");
                col.Item().Text($"Téléphone : {client.Telephone ?? "N/A"}");
                col.Item().Text($"Adresse : {client.Adresse ?? "N/A"}");
            });
        }

        private void ComposeTable(IContainer container, List<DetailsCommandeClient> details)
        {
            container.Table(table =>
            {
                // Définition des colonnes
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3); // Produit
                    columns.RelativeColumn(1); // Quantité
                    columns.RelativeColumn(1); // Prix unitaire
                    columns.RelativeColumn(1); // Total
                });

                // En-tête du tableau
                table.Header(header =>
                {
                    header.Cell().Background(Colors.Teal.Medium).Padding(8).Text("Produit").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Teal.Medium).Padding(8).AlignCenter().Text("Qté").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Teal.Medium).Padding(8).AlignRight().Text("Prix unit.").Bold().FontColor(Colors.White);
                    header.Cell().Background(Colors.Teal.Medium).Padding(8).AlignRight().Text("Total").Bold().FontColor(Colors.White);
                });

                // Lignes du tableau
                foreach (var detail in details)
                {
                    var sousTotal = detail.Quantite * detail.PrixUnit - (detail.Remise ?? 0);

                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                        .Text(detail.Produit?.Nom ?? "Produit");
                    
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                        .AlignCenter().Text(detail.Quantite.ToString());
                    
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                        .AlignRight().Text($"{detail.PrixUnit:N2} MAD");
                    
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                        .AlignRight().Text($"{sousTotal:N2} MAD");
                }
            });
        }

        private void ComposeTotal(IContainer container, decimal total)
        {
            container.AlignRight().Width(200).Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text("Sous-total :").AlignRight();
                    row.ConstantItem(100).Text($"{total:N2} MAD").AlignRight();
                });

                col.Item().Row(row =>
                {
                    row.RelativeItem().Text("Livraison :").AlignRight();
                    row.ConstantItem(100).Text("Gratuite").AlignRight().FontColor(Colors.Green.Medium);
                });

                col.Item().PaddingTop(5).BorderTop(2).BorderColor(Colors.Teal.Medium).PaddingTop(5).Row(row =>
                {
                    row.RelativeItem().Text("TOTAL TTC :").Bold().FontSize(14).AlignRight();
                    row.ConstantItem(100).Text($"{total:N2} MAD").Bold().FontSize(14).AlignRight().FontColor(Colors.Teal.Medium);
                });
            });
        }

        private void ComposeLegalInfo(IContainer container)
        {
            container.Background(Colors.Grey.Lighten4).Padding(10).Column(col =>
            {
                col.Item().Text("Mentions légales").Bold().FontSize(10).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(5).Text("Cette facture est générée automatiquement suite à votre paiement en ligne.")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Text("TVA non applicable - Article 293 B du CGI")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Text("Merci pour votre confiance !")
                    .FontSize(9).FontColor(Colors.Grey.Darken1).Italic();
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Column(col =>
            {
                col.Item().BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(10);
                col.Item().Text("ParaCare - Votre parapharmacie en ligne de confiance").FontSize(9).FontColor(Colors.Grey.Medium);
                col.Item().Text("www.paracare.ma | contact@paracare.ma | +212 5XX XX XX XX").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        }

        public string SauvegarderFacture(byte[] pdfBytes, int commandeId)
        {
            string facturesFolder = Path.Combine(_env.WebRootPath, "factures");
            Directory.CreateDirectory(facturesFolder);

            string fileName = $"facture_{commandeId}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
            string filePath = Path.Combine(facturesFolder, fileName);

            File.WriteAllBytes(filePath, pdfBytes);

            return $"/factures/{fileName}";
        }
    }
}

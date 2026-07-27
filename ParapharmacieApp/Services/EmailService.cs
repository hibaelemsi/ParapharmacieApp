using System.Net;
using System.Net.Mail;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Services
{
    public interface IEmailService
    {
        Task<bool> EnvoyerConfirmationCommandeAsync(Client client, CommandesClient commande, List<DetailsCommandeClient> details, decimal total);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> EnvoyerConfirmationCommandeAsync(Client client, CommandesClient commande, List<DetailsCommandeClient> details, decimal total)
        {
            bool emailActif = _configuration.GetValue<bool>("Email:Activer");
            
            if (!emailActif)
            {
                _logger.LogInformation("Service email désactivé. Email de confirmation non envoyé pour la commande #{CommandeId}", commande.Id);
                return false;
            }

            try
            {
                var smtpServer = _configuration["Email:SmtpServer"];
                var smtpPort = _configuration.GetValue<int>("Email:SmtpPort");
                var senderEmail = _configuration["Email:SenderEmail"];
                var senderPassword = _configuration["Email:SenderPassword"];
                var senderName = _configuration["Email:SenderName"];

                if (string.IsNullOrEmpty(client.Email))
                {
                    _logger.LogWarning("Pas d'email pour le client {ClientId}", client.Id);
                    return false;
                }

                // Construire le contenu de l'email
                string sujet = $"ParaCare - Confirmation de votre commande #{commande.Id}";
                string corps = GenererCorpsEmail(client, commande, details, total);

                using var smtp = new SmtpClient(smtpServer, smtpPort)
                {
                    Credentials = new NetworkCredential(senderEmail, senderPassword),
                    EnableSsl = true
                };

                var message = new MailMessage
                {
                    From = new MailAddress(senderEmail!, senderName),
                    Subject = sujet,
                    Body = corps,
                    IsBodyHtml = true
                };
                message.To.Add(client.Email);

                await smtp.SendMailAsync(message);
                
                _logger.LogInformation("Email de confirmation envoyé pour la commande #{CommandeId} à {Email}", commande.Id, client.Email);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'envoi de l'email de confirmation pour la commande #{CommandeId}", commande.Id);
                return false;
            }
        }

        private string GenererCorpsEmail(Client client, CommandesClient commande, List<DetailsCommandeClient> details, decimal total)
        {
            var produitsHtml = string.Join("", details.Select(d => $@"
                <tr>
                    <td style='padding: 10px; border-bottom: 1px solid #eee;'>{d.Produit?.Nom ?? "Produit"}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: center;'>{d.Quantite}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: right;'>{d.PrixUnit:N2} MAD</td>
                    <td style='padding: 10px; border-bottom: 1px solid #eee; text-align: right;'>{(d.Quantite * d.PrixUnit):N2} MAD</td>
                </tr>"));

            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(90deg, #f8c8dc, #f3a6c8); padding: 20px; text-align: center; border-radius: 10px 10px 0 0; }}
        .header h1 {{ color: white; margin: 0; }}
        .content {{ background: #fff; padding: 20px; border: 1px solid #eee; }}
        .order-info {{ background: #f9f9f9; padding: 15px; border-radius: 5px; margin: 15px 0; }}
        .products-table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        .products-table th {{ background: #f3a6c8; color: white; padding: 10px; text-align: left; }}
        .total-row {{ background: #f9f9f9; font-weight: bold; }}
        .footer {{ text-align: center; padding: 20px; color: #666; font-size: 12px; }}
        .btn {{ display: inline-block; background: #f3a6c8; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; margin: 10px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>??? ParaCare</h1>
        </div>
        <div class='content'>
            <h2>Merci pour votre commande, {client.Nom} !</h2>
            <p>Votre commande a été confirmée et {(commande.Statut == "Payée" ? "payée avec succès" : "est en cours de traitement")}.</p>
            
            <div class='order-info'>
                <p><strong>N° de commande :</strong> #{commande.Id}</p>
                <p><strong>Date :</strong> {commande.DateCommande:dd/MM/yyyy à HH:mm}</p>
                <p><strong>Statut :</strong> {commande.Statut}</p>
                <p><strong>Mode de paiement :</strong> {(commande.Statut == "Payée" ? "Carte bancaire" : "Paiement à la livraison")}</p>
            </div>

            <h3>?? Détails de votre commande</h3>
            <table class='products-table'>
                <thead>
                    <tr>
                        <th>Produit</th>
                        <th style='text-align: center;'>Qté</th>
                        <th style='text-align: right;'>Prix unit.</th>
                        <th style='text-align: right;'>Total</th>
                    </tr>
                </thead>
                <tbody>
                    {produitsHtml}
                    <tr class='total-row'>
                        <td colspan='3' style='padding: 10px; text-align: right;'>TOTAL</td>
                        <td style='padding: 10px; text-align: right;'>{total:N2} MAD</td>
                    </tr>
                </tbody>
            </table>

            <div class='order-info'>
                <h4>?? Adresse de livraison</h4>
                <p>{client.Nom}<br>
                {client.Telephone}<br>
                {client.Adresse}</p>
            </div>

            <p style='text-align: center;'>
                <a href='#' class='btn'>Suivre ma commande</a>
            </p>

            <p>Si vous avez des questions, n'hésitez pas à nous contacter.</p>
            <p>Merci de votre confiance !</p>
            <p><strong>L'équipe ParaCare</strong></p>
        </div>
        <div class='footer'>
            <p>© 2025 ParaCare - Tous droits réservés</p>
            <p>Cet email a été envoyé automatiquement, merci de ne pas y répondre.</p>
        </div>
    </div>
</body>
</html>";
        }
    }
}

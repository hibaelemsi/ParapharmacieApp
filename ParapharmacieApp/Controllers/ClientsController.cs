using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Models;

namespace ParapharmacieApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClientsController : Controller
    {
        private readonly ParapharmacieContext _context;

        public ClientsController(ParapharmacieContext context)
        {
            _context = context;
        }

        // GET: Clients
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            int pageSize = 10;

            var query = _context.Clients
                .Include(c => c.CommandesClients)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchLower = search.ToLower();
                query = query.Where(c => c.Nom.ToLower().Contains(searchLower)
                    || (c.Email != null && c.Email.ToLower().Contains(searchLower))
                    || (c.Telephone != null && c.Telephone.Contains(search)));
            }

            // Statistiques
            var allClients = await _context.Clients.Include(c => c.CommandesClients).ToListAsync();
            ViewBag.TotalClients = allClients.Count;
            ViewBag.ClientsActifs = allClients.Count(c => c.CommandesClients.Any());
            ViewBag.TotalCommandes = await _context.CommandesClients.CountAsync();
            ViewBag.TotalPointsFidelite = allClients.Sum(c => c.PointsFidelite ?? 0);

            // Pagination
            int totalItems = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var clients = await query
                .OrderByDescending(c => c.CommandesClients.Count)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(clients);
        }

        // GET: Clients/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients
                .Include(c => c.CommandesClients)
                    .ThenInclude(cmd => cmd.DetailsCommandeClients)
                        .ThenInclude(d => d.Produit)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (client == null)
                return NotFound();

            // Calculer le total des achats
            decimal totalAchats = 0;
            foreach (var cmd in client.CommandesClients.Where(c => c.Statut != "Annulée"))
            {
                totalAchats += cmd.DetailsCommandeClients.Sum(d => d.Quantite * d.PrixUnit - (d.Remise ?? 0));
            }
            ViewBag.TotalAchats = totalAchats;

            return View(client);
        }

        // GET: Clients/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients.FindAsync(id);
            if (client == null)
                return NotFound();

            return View(client);
        }

        // POST: Clients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Client client)
        {
            if (id != client.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(client);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Client modifié avec succès !";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClientExists(client.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(client);
        }

        // GET: Clients/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var client = await _context.Clients
                .Include(c => c.CommandesClients)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (client == null)
                return NotFound();

            return View(client);
        }

        // POST: Clients/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var client = await _context.Clients
                .Include(c => c.CommandesClients)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (client != null)
            {
                if (client.CommandesClients.Any())
                {
                    TempData["Error"] = "Impossible de supprimer ce client car il a des commandes associées.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Clients.Remove(client);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Client supprimé avec succès !";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Clients/AjouterPoints
        [HttpPost]
        public async Task<IActionResult> AjouterPoints(int id, int points)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null)
                return Json(new { success = false, message = "Client introuvable" });

            client.PointsFidelite = (client.PointsFidelite ?? 0) + points;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"{points} points ajoutés", nouveauTotal = client.PointsFidelite });
        }

        // POST: Clients/UpdateStatutCommande
        [HttpPost]
        public async Task<IActionResult> UpdateStatutCommande(int commandeId, string statut)
        {
            var commande = await _context.CommandesClients.FindAsync(commandeId);
            if (commande == null)
                return Json(new { success = false, message = "Commande introuvable" });

            commande.Statut = statut;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Statut mis à jour : {statut}" });
        }

        private bool ClientExists(int id)
        {
            return _context.Clients.Any(e => e.Id == id);
        }
    }
}

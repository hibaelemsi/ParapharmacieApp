using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ParapharmacieApp.Data;
using ParapharmacieApp.Models;
using ParapharmacieApp.Services;
using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace ParapharmacieApp
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // =========================================
            // 🔹 1) Configuration des services
            // =========================================

            builder.Services.AddControllersWithViews()
                .AddMvcOptions(options =>
                {
                    // Configurer le model binder pour accepter la virgule comme séparateur décimal
                    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
                        fieldName => $"Le champ {fieldName} doit être un nombre valide.");
                });

            // 🔹 DbContext pour Identity (Authentification et rôles)
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection"))
            );

            // 🔹 DbContext pour la base métier (Produits, Clients, Commandes...)
            builder.Services.AddDbContext<ParapharmacieContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection"))
            );

            builder.Services.AddRazorPages();

            // 🔹 Ajout des sessions (pour le paiement Stripe)
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // 🔹 Service d'envoi d'emails
            builder.Services.AddScoped<IEmailService, EmailService>();

            // 🔹 Service de génération de factures
            builder.Services.AddScoped<IFactureService, FactureService>();

            // 🔹 Service de gestion des promotions
            builder.Services.AddScoped<IPromotionService, PromotionService>();

            // 🔹 Ajout d'Identity + Rôles
            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddRoles<IdentityRole>()  // Nécessaire pour Admin
            .AddEntityFrameworkStores<ApplicationDbContext>();


            var app = builder.Build();


            // =========================================
            // 🔹 2) Configuration du pipeline HTTP
            // =========================================

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            // 🔹 Configuration de la localisation (pour accepter virgule et point)
            var supportedCultures = new[] { new CultureInfo("fr-FR"), new CultureInfo("en-US") };
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture("fr-FR"),
                SupportedCultures = supportedCultures,
                SupportedUICultures = supportedCultures
            });

            app.UseRouting();

            app.UseSession();          // Nécessaire pour Stripe

            app.UseAuthentication();   // Obligatoire pour Identity
            app.UseAuthorization();    // Obligatoire pour [Authorize]

            app.MapRazorPages();       // Pages Login/Register

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}"
            );


            // =========================================
            // 🔹 3) Création automatique d'un Admin
            // =========================================

            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                await CreateAdmin(services);
            }


            // Fonction de création Admin
            static async Task CreateAdmin(IServiceProvider services)
            {
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

                // 🔸 Créer rôle Admin s'il n'existe pas
                if (!await roleManager.RoleExistsAsync("Admin"))
                {
                    await roleManager.CreateAsync(new IdentityRole("Admin"));
                }

                // 🔸 Création admin par défaut
                string adminEmail = "admin@para.com";
                string adminPassword = "Admin123!";

                var adminUser = await userManager.FindByEmailAsync(adminEmail);

                if (adminUser == null)
                {
                    adminUser = new IdentityUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail
                    };

                    await userManager.CreateAsync(adminUser, adminPassword);
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }


            // =========================================
            // 🔹 4) Lancement de l'application
            // =========================================

            await app.RunAsync();
        }
    }
}

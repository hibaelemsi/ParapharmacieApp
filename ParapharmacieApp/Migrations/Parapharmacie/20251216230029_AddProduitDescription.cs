using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParapharmacieApp.Migrations.Parapharmacie
{
    /// <inheritdoc />
    public partial class AddProduitDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Categori__3214EC074B131AA0", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Clients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Telephone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Adresse = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    PointsFidelite = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Clients__3214EC074FD53A63", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Fournisseurs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Telephone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Adresse = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Fourniss__3214EC071BD006A8", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Produits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Prix = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    QuantiteEnStock = table.Column<int>(type: "int", nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CategorieId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Produits__3214EC07104DC022", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Produits_Categories",
                        column: x => x.CategorieId,
                        principalTable: "Categories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CommandesClient",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    DateCommande = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    Statut = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "En attente"),
                    MontantTotal = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Commande__3214EC07AE4F10C4", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommandesClient_Clients",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Panier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<int>(type: "int", nullable: false),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    MontantTotal = table.Column<decimal>(type: "decimal(10,2)", nullable: true, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Panier__3214EC070124B35A", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Panier_Clients",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Ventes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DateVente = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    ClientId = table.Column<int>(type: "int", nullable: true),
                    Total = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Ventes__3214EC070A1C9A07", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ventes_Clients",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CommandesFournisseur",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DateCommande = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    FournisseurId = table.Column<int>(type: "int", nullable: false),
                    Statut = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "En attente")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Commande__3214EC071433B175", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommandesFournisseur_Fournisseurs",
                        column: x => x.FournisseurId,
                        principalTable: "Fournisseurs",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DetailsCommandeClient",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommandeId = table.Column<int>(type: "int", nullable: false),
                    ProduitId = table.Column<int>(type: "int", nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false),
                    PrixUnit = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Remise = table.Column<decimal>(type: "decimal(10,2)", nullable: true, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__DetailsC__3214EC072104D8F0", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DetailsCommandeClient_Commandes",
                        column: x => x.CommandeId,
                        principalTable: "CommandesClient",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DetailsCommandeClient_Produits",
                        column: x => x.ProduitId,
                        principalTable: "Produits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Livraison",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommandeId = table.Column<int>(type: "int", nullable: false),
                    AdresseLivraison = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    DateLivraisonSouhaite = table.Column<DateTime>(type: "datetime", nullable: true),
                    StatutLivraison = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "En préparation")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Livraiso__3214EC07232F13FA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Livraison_Commandes",
                        column: x => x.CommandeId,
                        principalTable: "CommandesClient",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PaiementsCommande",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommandeId = table.Column<int>(type: "int", nullable: false),
                    DatePaiement = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "(getdate())"),
                    Montant = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    ModePaiement = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Paiement__3214EC07F7852097", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaiementsCommande_Commandes",
                        column: x => x.CommandeId,
                        principalTable: "CommandesClient",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PanierItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PanierId = table.Column<int>(type: "int", nullable: false),
                    ProduitId = table.Column<int>(type: "int", nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    PrixUnit = table.Column<decimal>(type: "decimal(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PanierIt__3214EC07FEC989D8", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PanierItems_Panier",
                        column: x => x.PanierId,
                        principalTable: "Panier",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PanierItems_Produits",
                        column: x => x.ProduitId,
                        principalTable: "Produits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DetailsVente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VenteId = table.Column<int>(type: "int", nullable: false),
                    ProduitId = table.Column<int>(type: "int", nullable: false),
                    Quantite = table.Column<int>(type: "int", nullable: false),
                    PrixUnitaire = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Remise = table.Column<decimal>(type: "decimal(10,2)", nullable: true, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__DetailsV__3214EC0747103F5A", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DetailsVente_Produits",
                        column: x => x.ProduitId,
                        principalTable: "Produits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DetailsVente_Ventes",
                        column: x => x.VenteId,
                        principalTable: "Ventes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DetailsCommandeFournisseur",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommandeId = table.Column<int>(type: "int", nullable: false),
                    ProduitId = table.Column<int>(type: "int", nullable: false),
                    QuantiteCommandee = table.Column<int>(type: "int", nullable: false),
                    PrixAchat = table.Column<decimal>(type: "decimal(10,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__DetailsC__3214EC07C9CDEDEA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DCF_Commandes",
                        column: x => x.CommandeId,
                        principalTable: "CommandesFournisseur",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DCF_Produits",
                        column: x => x.ProduitId,
                        principalTable: "Produits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommandesClient_ClientId",
                table: "CommandesClient",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_CommandesFournisseur_FournisseurId",
                table: "CommandesFournisseur",
                column: "FournisseurId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsCommandeClient_CommandeId",
                table: "DetailsCommandeClient",
                column: "CommandeId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsCommandeClient_ProduitId",
                table: "DetailsCommandeClient",
                column: "ProduitId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsCommandeFournisseur_CommandeId",
                table: "DetailsCommandeFournisseur",
                column: "CommandeId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsCommandeFournisseur_ProduitId",
                table: "DetailsCommandeFournisseur",
                column: "ProduitId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsVente_ProduitId",
                table: "DetailsVente",
                column: "ProduitId");

            migrationBuilder.CreateIndex(
                name: "IX_DetailsVente_VenteId",
                table: "DetailsVente",
                column: "VenteId");

            migrationBuilder.CreateIndex(
                name: "IX_Livraison_CommandeId",
                table: "Livraison",
                column: "CommandeId");

            migrationBuilder.CreateIndex(
                name: "IX_PaiementsCommande_CommandeId",
                table: "PaiementsCommande",
                column: "CommandeId");

            migrationBuilder.CreateIndex(
                name: "IX_Panier_ClientId",
                table: "Panier",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_PanierItems_PanierId",
                table: "PanierItems",
                column: "PanierId");

            migrationBuilder.CreateIndex(
                name: "IX_PanierItems_ProduitId",
                table: "PanierItems",
                column: "ProduitId");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_CategorieId",
                table: "Produits",
                column: "CategorieId");

            migrationBuilder.CreateIndex(
                name: "UQ__Produits__062B9EB859D34EBA",
                table: "Produits",
                column: "Reference",
                unique: true,
                filter: "[Reference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Ventes_ClientId",
                table: "Ventes",
                column: "ClientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DetailsCommandeClient");

            migrationBuilder.DropTable(
                name: "DetailsCommandeFournisseur");

            migrationBuilder.DropTable(
                name: "DetailsVente");

            migrationBuilder.DropTable(
                name: "Livraison");

            migrationBuilder.DropTable(
                name: "PaiementsCommande");

            migrationBuilder.DropTable(
                name: "PanierItems");

            migrationBuilder.DropTable(
                name: "CommandesFournisseur");

            migrationBuilder.DropTable(
                name: "Ventes");

            migrationBuilder.DropTable(
                name: "CommandesClient");

            migrationBuilder.DropTable(
                name: "Panier");

            migrationBuilder.DropTable(
                name: "Produits");

            migrationBuilder.DropTable(
                name: "Fournisseurs");

            migrationBuilder.DropTable(
                name: "Clients");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}

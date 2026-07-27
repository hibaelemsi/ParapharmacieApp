using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("Livraison")]
public partial class Livraison
{
    [Key]
    public int Id { get; set; }

    public int CommandeId { get; set; }

    [StringLength(250)]
    public string AdresseLivraison { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime? DateLivraisonSouhaite { get; set; }

    [StringLength(50)]
    public string StatutLivraison { get; set; } = null!;

    [ForeignKey("CommandeId")]
    [InverseProperty("Livraisons")]
    public virtual CommandesClient Commande { get; set; } = null!;
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

public partial class Vente
{
    [Key]
    public int Id { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DateVente { get; set; }

    public int? ClientId { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Total { get; set; }

    [ForeignKey("ClientId")]
    [InverseProperty("Ventes")]
    public virtual Client? Client { get; set; }

    [InverseProperty("Vente")]
    public virtual ICollection<DetailsVente> DetailsVentes { get; set; } = new List<DetailsVente>();
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

public partial class Fournisseur
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Nom { get; set; } = null!;

    [StringLength(20)]
    public string? Telephone { get; set; }

    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    [InverseProperty("Fournisseur")]
    public virtual ICollection<CommandesFournisseur> CommandesFournisseurs { get; set; } = new List<CommandesFournisseur>();
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

public partial class Client
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Nom { get; set; } = null!;

    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Telephone { get; set; }

    [StringLength(250)]
    public string? Adresse { get; set; }

    public int? PointsFidelite { get; set; }

    [InverseProperty("Client")]
    public virtual ICollection<CommandesClient> CommandesClients { get; set; } = new List<CommandesClient>();

    [InverseProperty("Client")]
    public virtual ICollection<Panier> Paniers { get; set; } = new List<Panier>();

    [InverseProperty("Client")]
    public virtual ICollection<Vente> Ventes { get; set; } = new List<Vente>();
}

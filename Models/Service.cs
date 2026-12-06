using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class Service
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480)]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0.01", "1000000")]
    [Column(TypeName = "numeric(10,2)")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;
}
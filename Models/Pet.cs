using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikTakip.Models;

public class Pet
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Breed { get; set; }

    public DateOnly DateOfBirth { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public ApplicationUser Owner { get; set; } = null!;
}
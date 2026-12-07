using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikTakip.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly AdministeredOn { get; set; }

    public DateOnly? NextDueDate { get; set; }

    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
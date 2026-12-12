using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hayvan adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Ağırlık zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "{0}, 0,01 kg ile 1000 kg arasında olmalıdır.")]
    [Column(TypeName = "numeric(6,2)")]
    [Display(Name = "Ağırlık (kg)")]
    public decimal? WeightKg { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly DateOfBirth { get; set; }

    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Cinsiyet")]
    public string? Gender { get; set; }

    [Required(ErrorMessage = "Hayvan sahibi seçilmelidir.")]
    [Display(Name = "Hayvan sahibi")]
    public string OwnerId { get; set; } = string.Empty;

    [ValidateNever]
    public ApplicationUser Owner { get; set; } = null!;
}
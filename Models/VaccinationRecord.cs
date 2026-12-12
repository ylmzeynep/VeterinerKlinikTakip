using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikTakip.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [ValidateNever]
    public Pet Pet { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Display(Name = "Uygulandığı tarih")]
    public DateOnly AdministeredOn { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [Display(Name = "Uygulayan veteriner")]
    public int? VeterinarianId { get; set; }

    [ValidateNever]
    public Veterinarian? Veterinarian { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
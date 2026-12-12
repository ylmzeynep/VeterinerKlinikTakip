using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [NotMapped]
    [Display(Name = "Ad Soyad")]
    public string FullName => $"{FirstName} {LastName}";

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık alanı")]
    public string Specialty { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? PhoneNumber { get; set; }

    [StringLength(500)]
    [Display(Name = "Özgeçmiş")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}
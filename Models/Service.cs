using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hizmet adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "{0}, 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0.01", "1000000",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "{0}, 0,01 TL ile 1.000.000 TL arasında olmalıdır.")]
    [Column(TypeName = "numeric(10,2)")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

        [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    public Clinic? Clinic { get; set; }

    public ICollection<Veterinarian> Veterinarians { get; set; }
        = new List<Veterinarian>();
}
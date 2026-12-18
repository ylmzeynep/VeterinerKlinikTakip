using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikTakip.Models;

public class Appointment
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    [ValidateNever]
    public Clinic? Clinic { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [ValidateNever]
    public Pet Pet { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }

    [ValidateNever]
    public Veterinarian Veterinarian { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [ValidateNever]
    public Service Service { get; set; } = null!;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Randevu tarihi ve saati")]
    [Column(TypeName = "timestamp without time zone")]
    public DateTime AppointmentDate { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Durum")]
    public string Status { get; set; } = "Bekliyor";

    [StringLength(500)]
    [Display(Name = "Muayene notu")]
    public string? Notes { get; set; }
}
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikTakip.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Klinik adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(30)]
    [Display(Name = "Telefon")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public ICollection<ClinicWorkingHour> WorkingHours { get; set; }
        = new List<ClinicWorkingHour>();

    public ICollection<Service> Services { get; set; }
        = new List<Service>();

    public ICollection<Veterinarian> Veterinarians { get; set; }
        = new List<Veterinarian>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    [Column(TypeName = "timestamp without time zone")]
    public DateTime AppointmentDate { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Beklemede";

    [StringLength(500)]
    public string? Notes { get; set; }
}
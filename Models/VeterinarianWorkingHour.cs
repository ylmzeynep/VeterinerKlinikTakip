using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikTakip.Models;

public class VeterinarianWorkingHour
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    [Range(0, 6)]
    [Display(Name = "Haftanın günü")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Kapalı")]
    public bool IsClosed { get; set; }

    [Column(TypeName = "time without time zone")]
    [Display(Name = "Sabah başlangıcı")]
    public TimeOnly? MorningStart { get; set; }

    [Column(TypeName = "time without time zone")]
    [Display(Name = "Sabah bitişi")]
    public TimeOnly? MorningEnd { get; set; }

    [Column(TypeName = "time without time zone")]
    [Display(Name = "Öğleden sonra başlangıcı")]
    public TimeOnly? AfternoonStart { get; set; }

    [Column(TypeName = "time without time zone")]
    [Display(Name = "Öğleden sonra bitişi")]
    public TimeOnly? AfternoonEnd { get; set; }
}
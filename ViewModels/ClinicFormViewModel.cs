using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikTakip.ViewModels;

public class WeeklyHoursInput
{
    public DayOfWeek DayOfWeek { get; set; }
    public bool IsClosed { get; set; }

    public TimeOnly? MorningStart { get; set; }
    public TimeOnly? MorningEnd { get; set; }
    public TimeOnly? AfternoonStart { get; set; }
    public TimeOnly? AfternoonEnd { get; set; }

    public static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    public static WeeklyHoursInput Default(DayOfWeek day)
    {
        bool closed = day == DayOfWeek.Sunday;

        return new WeeklyHoursInput
        {
            DayOfWeek = day,
            IsClosed = closed,
            MorningStart = closed ? null : new TimeOnly(9, 0),
            MorningEnd = closed ? null : new TimeOnly(12, 0),
            AfternoonStart = closed ? null : new TimeOnly(13, 30),
            AfternoonEnd = closed ? null : new TimeOnly(17, 0)
        };
    }

    public IEnumerable<ValidationResult> Validate(string fieldPrefix)
    {
        if (IsClosed)
        {
            yield break;
        }

        if (!MorningStart.HasValue || !MorningEnd.HasValue ||
            !AfternoonStart.HasValue || !AfternoonEnd.HasValue)
        {
            yield return new ValidationResult(
                "Açık günlerde iki çalışma aralığını da doldurunuz.",
                new[] { fieldPrefix });

            yield break;
        }

        if (MorningStart.Value >= MorningEnd.Value)
        {
            yield return new ValidationResult(
                "Sabah başlangıcı, sabah bitişinden önce olmalıdır.",
                new[] { fieldPrefix });
        }

        if (AfternoonStart.Value >= AfternoonEnd.Value)
        {
            yield return new ValidationResult(
                "Öğleden sonra başlangıcı, bitişinden önce olmalıdır.",
                new[] { fieldPrefix });
        }

        if (MorningEnd.Value > AfternoonStart.Value)
        {
            yield return new ValidationResult(
                "Sabah çalışma aralığı öğleden sonraki aralıkla çakışamaz.",
                new[] { fieldPrefix });
        }
    }
}

public class ClinicFormViewModel : IValidatableObject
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

    public List<WeeklyHoursInput> WorkingHours { get; set; } =
        Enumerable.Range(0, 7)
            .Select(day => WeeklyHoursInput.Default((DayOfWeek)day))
            .ToList();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (WorkingHours == null ||
            WorkingHours.Count != 7 ||
            WorkingHours.Select(item => item.DayOfWeek).Distinct().Count() != 7)
        {
            yield return new ValidationResult(
                "Haftanın yedi günü için çalışma bilgisi bulunmalıdır.",
                new[] { nameof(WorkingHours) });

            yield break;
        }

        for (int i = 0; i < WorkingHours.Count; i++)
        {
            foreach (var error in WorkingHours[i].Validate(
                        $"WorkingHours[{i}]"))
            {
                yield return error;
            }
        }
    }
}
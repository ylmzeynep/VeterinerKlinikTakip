namespace VeterinerKlinikTakip.ViewModels;

public class VeterinarianHoursViewModel
{
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; } = string.Empty;

    public List<WeeklyHoursInput> WorkingHours { get; set; } = new();
}
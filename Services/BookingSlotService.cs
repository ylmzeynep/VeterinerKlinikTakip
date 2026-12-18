using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;

namespace VeterinerKlinikTakip.Services;

public record BookingSlot(
    DateTime Start,
    bool Available,
    string Reason);

public class BookingSlotService
{
    private readonly ApplicationDbContext _context;

    public BookingSlotService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static DateTime ClinicNow =>
        DateTime.SpecifyKind(
            DateTime.UtcNow.AddHours(3),
            DateTimeKind.Unspecified);

    public async Task<List<BookingSlot>> GetSlotsAsync(
        int veterinarianId,
        int serviceId,
        DateOnly day,
        int? excludedId = null)
    {
        var slots = new List<BookingSlot>();

        var vet = await _context.Veterinarians
            .Include(v => v.WorkingHours)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v =>
                v.Id == veterinarianId && v.IsActive);

        var service = await _context.Services
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId && s.IsActive);

        if (vet == null || service == null ||
            vet.ClinicId == null ||
            service.ClinicId != vet.ClinicId ||
            !vet.Services.Any(s => s.Id == serviceId) ||
            service.DurationMinutes <= 0)
        {
            return slots;
        }

        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c =>
                c.Id == vet.ClinicId && c.IsActive);

        var clinicHour = clinic?.WorkingHours
            .FirstOrDefault(h => h.DayOfWeek == day.DayOfWeek);

        var vetHour = vet.WorkingHours
            .FirstOrDefault(h => h.DayOfWeek == day.DayOfWeek);

        var busy = await _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.Status != "Reddedildi" &&
                (!excludedId.HasValue || a.Id != excludedId.Value))
            .ToListAsync();

        var starts = new List<TimeOnly>();

        for (var t = new TimeOnly(9, 0);
             t < new TimeOnly(12, 0);
             t = t.AddMinutes(30))
        {
            starts.Add(t);
        }

        for (var t = new TimeOnly(13, 30);
             t < new TimeOnly(17, 0);
             t = t.AddMinutes(30))
        {
            starts.Add(t);
        }

        foreach (var time in starts)
        {
            var start = day.ToDateTime(time);
            var end = start.AddMinutes(service.DurationMinutes);

            bool morning = time < new TimeOnly(12, 0);

            var sessionEnd = morning
                ? new TimeOnly(12, 0)
                : new TimeOnly(17, 0);

            bool withinHours =
                clinicHour != null && !clinicHour.IsClosed &&
                vetHour != null && !vetHour.IsClosed &&
                FitsWindow(start, end, day,
                    morning ? clinicHour.MorningStart : clinicHour.AfternoonStart,
                    morning ? clinicHour.MorningEnd : clinicHour.AfternoonEnd) &&
                FitsWindow(start, end, day,
                    morning ? vetHour.MorningStart : vetHour.AfternoonStart,
                    morning ? vetHour.MorningEnd : vetHour.AfternoonEnd) &&
                end <= day.ToDateTime(sessionEnd);

            string reason = "";

            if (start <= ClinicNow)
                reason = "Geçmiş saat";
            else if (!withinHours)
                reason = "Müsait değil";
            else if (busy.Any(a =>
                start < a.AppointmentDate.AddMinutes(a.Service.DurationMinutes) &&
                end > a.AppointmentDate))
                reason = "Dolu";

            slots.Add(new BookingSlot(start, reason == "", reason));
        }

        return slots;
    }

    private static bool FitsWindow(
        DateTime start,
        DateTime end,
        DateOnly day,
        TimeOnly? from,
        TimeOnly? until)
    {
        return from.HasValue && until.HasValue &&
            start >= day.ToDateTime(from.Value) &&
            end <= day.ToDateTime(until.Value);
    }
}
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;

namespace VeterinerKlinikTakip.Services;

public record BookingResult(
    bool Success,
    int? AppointmentId,
    string? Error);

public class AppointmentBookingService
{
    private readonly ApplicationDbContext _context;
    private readonly BookingSlotService _slots;

    public AppointmentBookingService(
        ApplicationDbContext context,
        BookingSlotService slots)
    {
        _context = context;
        _slots = slots;
    }

    public async Task<BookingResult> CreateAsync(
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true ||
            (!user.IsInRole("Admin") && !user.IsInRole("Member")))
        {
            return new(false, null, "Randevu oluşturma yetkiniz yok.");
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return new(false, null, "Kullanıcı kimliği doğrulanamadı.");
        }

        if (petId <= 0 || veterinarianId <= 0 || serviceId <= 0)
        {
            return new(false, null, "Hayvan, hekim ve hizmet seçiniz.");
        }

        var pets = _context.Pets.Where(p => p.Id == petId);

        if (!user.IsInRole("Admin"))
        {
            pets = pets.Where(p => p.OwnerId == userId);
        }

        if (!await pets.AnyAsync())
        {
            return new(false, null,
                "Seçilen hayvana erişim izniniz yok.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({veterinarianId}::bigint)");

        var slots = await _slots.GetSlotsAsync(
            veterinarianId,
            serviceId,
            DateOnly.FromDateTime(appointmentDate));

        if (!slots.Any(s =>
            s.Start == appointmentDate && s.Available))
        {
            return new(false, null,
                "Bu saat seçilemiyor. Hekim, hizmet ve müsait saatleri kontrol ediniz.");
        }

        var clinicId = await _context.Veterinarians
            .Where(v => v.Id == veterinarianId && v.IsActive)
            .Select(v => v.ClinicId)
            .FirstOrDefaultAsync();

        if (clinicId == null)
        {
            return new(false, null, "Hekimin kliniği bulunamadı.");
        }

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            ClinicId = clinicId,
            AppointmentDate = DateTime.SpecifyKind(
                appointmentDate, DateTimeKind.Unspecified),
            Status = "Bekliyor",
            Notes = null
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true, appointment.Id, null);
    }
}
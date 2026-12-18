using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Services;

namespace VeterinerKlinikTakip.Mcp;

[McpServerToolType]
public class ClinicTools
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AppointmentBookingService _bookingService;
    private readonly ServiceQueryService _serviceQuery;

    public ClinicTools(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor,
        AppointmentBookingService bookingService,
        ServiceQueryService serviceQuery)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _bookingService = bookingService;
        _serviceQuery = serviceQuery;
    }

    [McpServerTool]
    [Description("Aktif veteriner kliniğinin bilgilerini getirir.")]
    public async Task<string> GetClinicInfo()
    {
        var clinic = await _context.Clinics
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic == null)
            return "Aktif klinik bulunamadı.";

        return $"Klinik adı: {clinic.Name}\n" +
            $"Adres: {clinic.Address}\n" +
            $"Telefon: {clinic.PhoneNumber ?? "Belirtilmedi"}";
    }

    [McpServerTool]
    [Description("Aktif klinik hizmetlerini, sürelerini ve ücretlerini listeler.")]
    public async Task<string> GetServices()
    {
        var services = await _serviceQuery.GetServicesAsync();

        if (services.Count == 0)
            return "Aktif hizmet bulunamadı.";

        return string.Join("\n", services.Select(s =>
            $"{s.Name} | {s.DurationMinutes} dakika | {s.Price:N2} TL"));
    }

    [McpServerTool]
    [Description("Aktif veteriner hekimleri ve uzmanlık alanlarını listeler.")]
    public async Task<string> GetVeterinarians()
    {
        var veterinarians = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive)
            .OrderBy(v => v.LastName)
            .Select(v => new
            {
                v.FirstName,
                v.LastName,
                v.Specialty
            })
            .ToListAsync();

        if (veterinarians.Count == 0)
            return "Aktif veteriner bulunamadı.";

        return string.Join("\n", veterinarians.Select(v =>
            $"{v.FirstName} {v.LastName} | {v.Specialty}"));
    }

    [McpServerTool]
    [Description("Oturum açmış kullanıcının kendi hayvanının yaklaşan aşı dozunu getirir.")]
    public async Task<string> GetNextVaccination(
        [Description("Hayvanın sistemdeki ID numarası.")] int petId)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return "Aşı bilgilerini görmek için oturum açmalısınız.";
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return "Kullanıcı kimliği doğrulanamadı.";
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && p.OwnerId == userId)
            .Select(p => new { p.Id, p.Name })
            .FirstOrDefaultAsync();

        if (pet == null)
        {
            return "Hayvan bulunamadı veya bu hayvana erişim yetkiniz yok.";
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var vaccination = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.PetId == pet.Id
                && v.NextDueDate.HasValue
                && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new
            {
                v.VaccineName,
                v.NextDueDate
            })
            .FirstOrDefaultAsync();

        if (vaccination == null)
        {
            return $"{pet.Name} için yaklaşan aşı kaydı bulunamadı.";
        }

        return $"Hayvan: {pet.Name}\n" +
            $"Aşı adı: {vaccination.VaccineName}\n" +
            $"Sonraki doz tarihi: {vaccination.NextDueDate:dd.MM.yyyy}";
    }

    [McpServerTool]
    [Description("Oturum açmış kullanıcının hayvanı için randevu oluşturur.")]
    public async Task<string> CreateAppointment(
        [Description("Hayvanın ID numarası.")] int petId,
        [Description("Veteriner hekimin ID numarası.")] int veterinarianId,
        [Description("Hizmetin ID numarası.")] int serviceId,
        [Description("Klinik yerel saatine göre yyyy-MM-ddTHH:mm biçiminde randevu zamanı.")]
        string appointmentDate)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return "Randevu oluşturmak için oturum açmalısınız.";
        }

        if (!DateTime.TryParseExact(
            appointmentDate,
            "yyyy-MM-ddTHH:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out var date))
        {
            return "Tarih biçimi geçersiz. Örnek 2026-12-24T09:00";
        }

        var result = await _bookingService.CreateAsync(
            petId,
            veterinarianId,
            serviceId,
            date,
            user);

        if (!result.Success)
        {
            return result.Error ?? "Randevu oluşturulamadı.";
        }

        return $"Randevu oluşturuldu. Randevu numarası: {result.AppointmentId}. Durum: Bekliyor.";
    }
}
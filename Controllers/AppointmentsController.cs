using System;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;
using VeterinerKlinikTakip.Services;

namespace VeterinerKlinikTakip.Controllers;

[Authorize(Roles = "Admin,Member")]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly BookingSlotService _bookingSlots;
    private readonly AppointmentBookingService _bookingService;
    private readonly ServiceQueryService _serviceQuery;

    public AppointmentsController(
        ApplicationDbContext context,
        BookingSlotService bookingSlots,
        AppointmentBookingService bookingService,
        ServiceQueryService serviceQuery)
    {
        _context = context;
        _bookingSlots = bookingSlots;
        _bookingService = bookingService;
        _serviceQuery = serviceQuery;
    }

    private IQueryable<Appointment> GetAccessibleAppointments()
    {
        var query = _context.Appointments.AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return query.Where(a => false);

            query = query.Where(a => a.Pet.OwnerId == userId);
        }

        return query;
    }

    private IQueryable<Pet> GetAccessiblePets()
    {
        var query = _context.Pets.AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return query.Where(p => false);

            query = query.Where(p => p.OwnerId == userId);
        }

        return query;
    }

    public async Task<IActionResult> Index()
    {
        var appointments = await GetAccessibleAppointments()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    public async Task<IActionResult> Details(int? id)
    {
        var appointment = await GetAccessibleAppointments()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillDropdownsAsync();

        return View(new Appointment());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PetId,VeterinarianId,ServiceId,AppointmentDate")]
        Appointment appointment)
    {
        appointment.Status = "Bekliyor";
        appointment.Notes = null;

        ModelState.Remove(nameof(Appointment.Status));
        ModelState.Remove(nameof(Appointment.Notes));
        ModelState.Remove(nameof(Appointment.ClinicId));
        ModelState.Remove("Clinic");

        if (ModelState.IsValid)
        {
            var result = await _bookingService.CreateAsync(
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId,
                appointment.AppointmentDate,
                User);

            if (result.Success)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(
                string.Empty,
                result.Error ?? "Randevu oluşturulamadı.");
        }

        await FillDropdownsAsync(
            appointment.PetId,
            appointment.VeterinarianId,
            appointment.ServiceId);

        return View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var appointment = await GetAccessibleAppointments()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        if (!User.IsInRole("Admin") &&
            appointment.Status != "Bekliyor")
        {
            return Forbid();
        }

        await FillDropdownsAsync(
            appointment.PetId,
            appointment.VeterinarianId,
            appointment.ServiceId);

        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,PetId,VeterinarianId,ServiceId,AppointmentDate,Status,Notes")]
        Appointment input)
    {
        if (id != input.Id)
            return NotFound();

        var existing = await GetAccessibleAppointments()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (existing == null)
            return NotFound();

        bool isAdmin = User.IsInRole("Admin");

        if (!isAdmin)
        {
            if (existing.Status != "Bekliyor")
                return Forbid();

            input.Status = existing.Status;
            input.Notes = existing.Notes;

            ModelState.Remove(nameof(Appointment.Status));
            ModelState.Remove(nameof(Appointment.Notes));
        }
        else
        {
            string[] statuses =
            {
                "Bekliyor",
                "Onaylandı",
                "Reddedildi",
                "Tamamlandı"
            };

            if (!statuses.Contains(input.Status))
            {
                ModelState.AddModelError(
                    nameof(Appointment.Status),
                    "Geçerli bir durum seçiniz.");
            }
        }

        ModelState.Remove(nameof(Appointment.ClinicId));
        ModelState.Remove("Clinic");

        await ValidatePetAsync(input);

        bool scheduleChanged =
            input.VeterinarianId != existing.VeterinarianId ||
            input.ServiceId != existing.ServiceId ||
            input.AppointmentDate != existing.AppointmentDate;

        bool needsSlotValidation =
            scheduleChanged ||
            (existing.Status == "Reddedildi" &&
             input.Status != "Reddedildi");

        if (ModelState.IsValid)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await LockVeterinarianAsync(input.VeterinarianId);

            bool valid = !needsSlotValidation ||
                await ValidateSlotAsync(input, id);

            if (valid)
            {
                existing.PetId = input.PetId;
                existing.VeterinarianId = input.VeterinarianId;
                existing.ServiceId = input.ServiceId;
                existing.AppointmentDate = input.AppointmentDate;

                if (scheduleChanged)
                {
                    existing.ClinicId = await _context.Veterinarians
                        .Where(v => v.Id == input.VeterinarianId)
                        .Select(v => v.ClinicId)
                        .FirstAsync();
                }

                if (isAdmin)
                {
                    existing.Status = input.Status;
                    existing.Notes = input.Notes;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return RedirectToAction(nameof(Index));
            }
        }

        await FillDropdownsAsync(
            input.PetId,
            input.VeterinarianId,
            input.ServiceId);

        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots(
        int veterinarianId,
        int serviceId,
        string date,
        int? appointmentId = null)
    {
        if (!DateOnly.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var day))
        {
            return BadRequest();
        }

        if (appointmentId.HasValue && appointmentId.Value > 0)
        {
            var accessible = await GetAccessibleAppointments()
                .AnyAsync(a =>
                    a.Id == appointmentId.Value &&
                    (User.IsInRole("Admin") || a.Status == "Bekliyor"));

            if (!accessible)
                return Forbid();
        }

        var slots = await _bookingSlots.GetSlotsAsync(
            veterinarianId,
            serviceId,
            day,
            appointmentId > 0 ? appointmentId : null);

        return Json(slots.Select(s => new
        {
            value = s.Start.ToString(
                "yyyy-MM-ddTHH:mm",
                CultureInfo.InvariantCulture),
            label = s.Start.ToString("HH:mm"),
            available = s.Available,
            reason = s.Reason
        }));
    }

    private async Task<bool> ValidateSlotAsync(
        Appointment appointment,
        int? excludedId = null)
    {
        var day = DateOnly.FromDateTime(
            appointment.AppointmentDate);

        var slots = await _bookingSlots.GetSlotsAsync(
            appointment.VeterinarianId,
            appointment.ServiceId,
            day,
            excludedId);

        if (!slots.Any(s =>
            s.Start == appointment.AppointmentDate && s.Available))
        {
            ModelState.AddModelError(
                nameof(Appointment.AppointmentDate),
                "Bu saat seçilemiyor. Hekim, hizmet ve müsait saatleri kontrol ediniz.");

            return false;
        }

        return true;
    }

    private async Task LockVeterinarianAsync(int veterinarianId)
    {
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({veterinarianId}::bigint)");
    }

    private async Task ValidatePetAsync(Appointment appointment)
    {
        if (!await GetAccessiblePets()
            .AnyAsync(p => p.Id == appointment.PetId))
        {
            ModelState.AddModelError(
                nameof(Appointment.PetId),
                "Seçilen hayvana erişim izniniz yok.");
        }
    }

    private async Task FillDropdownsAsync(
        int? petId = null,
        int? vetId = null,
        int? serviceId = null)
    {
        ViewData["PetId"] = new SelectList(
            await GetAccessiblePets()
                .OrderBy(p => p.Name)
                .ToListAsync(),
            "Id",
            "Name",
            petId);

        ViewData["VeterinarianId"] = new SelectList(
            await _context.Veterinarians
                .Where(v => v.IsActive)
                .OrderBy(v => v.LastName)
                .ToListAsync(),
            "Id",
            "FullName",
            vetId);

        ViewData["ServiceId"] = new SelectList(
            await _serviceQuery.GetServicesAsync(),
            "Id",
            "Name",
            serviceId);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        var appointment = await GetAccessibleAppointments()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        if (!User.IsInRole("Admin") &&
            appointment.Status != "Bekliyor")
        {
            return Forbid();
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await GetAccessibleAppointments()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
            return NotFound();

        if (!User.IsInRole("Admin") &&
            appointment.Status != "Bekliyor")
        {
            return Forbid();
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
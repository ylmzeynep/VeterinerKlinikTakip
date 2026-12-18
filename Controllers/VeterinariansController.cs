using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;
using Microsoft.AspNetCore.Authorization;
using VeterinerKlinikTakip.ViewModels;

namespace VeterinerKlinikTakip.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinariansController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.Veterinarians
            .OrderBy(v => v.LastName)
            .ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.Services)
            .Include(v => v.WorkingHours)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veterinarian == null)
            return NotFound();

        return View(veterinarian);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Veterinarian());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FirstName,LastName,Specialty,Email,PhoneNumber,Biography,IsActive")]
        Veterinarian veterinarian)
    {
        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(c => c.IsActive);

        if (clinic == null)
        {
            ModelState.AddModelError(string.Empty,
                "Önce aktif bir klinik tanımlayınız.");
            return View(veterinarian);
        }

        veterinarian.ClinicId = clinic.Id;
        ModelState.Remove(nameof(Veterinarian.ClinicId));

        if (!ModelState.IsValid)
            return View(veterinarian);

        _context.Veterinarians.Add(veterinarian);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
            return NotFound();

        return View(veterinarian);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,FirstName,LastName,Specialty,Email,PhoneNumber,Biography,IsActive")]
        Veterinarian input)
    {
        if (id != input.Id)
            return NotFound();

        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
            return NotFound();

        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(c => c.IsActive);

        if (clinic == null)
        {
            ModelState.AddModelError(string.Empty,
                "Aktif klinik bulunamadı.");
            return View(input);
        }

        ModelState.Remove(nameof(Veterinarian.ClinicId));

        if (!ModelState.IsValid)
            return View(input);

        veterinarian.FirstName = input.FirstName;
        veterinarian.LastName = input.LastName;
        veterinarian.Specialty = input.Specialty;
        veterinarian.Email = input.Email;
        veterinarian.PhoneNumber = input.PhoneNumber;
        veterinarian.Biography = input.Biography;
        veterinarian.IsActive = input.IsActive;
        veterinarian.ClinicId = clinic.Id;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AssignServices(int id)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veterinarian == null)
            return NotFound();

        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(c => c.IsActive);

        if (clinic == null)
            return BadRequest("Aktif klinik bulunamadı.");

        ViewData["AvailableServices"] = await _context.Services
            .Where(s => s.ClinicId == clinic.Id && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(veterinarian);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignServices(int id, int[]? serviceIds)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veterinarian == null)
            return NotFound();

        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(c => c.IsActive);

        if (clinic == null)
            return BadRequest("Aktif klinik bulunamadı.");

        serviceIds ??= System.Array.Empty<int>();

        var services = await _context.Services
            .Where(s => serviceIds.Contains(s.Id) &&
                        s.ClinicId == clinic.Id &&
                        s.IsActive)
            .ToListAsync();

        if (services.Count != serviceIds.Distinct().Count())
            return BadRequest("Geçersiz hizmet seçimi.");

        veterinarian.ClinicId = clinic.Id;
        veterinarian.Services.Clear();

        foreach (var service in services)
            veterinarian.Services.Add(service);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
            return NotFound();

        return View(veterinarian);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
            return NotFound();

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.VeterinarianId == id);

        var hasVaccinations = await _context.VaccinationRecords
            .AnyAsync(v => v.VeterinarianId == id);

        if (hasAppointments || hasVaccinations)
        {
            TempData["VeterinarianError"] =
                "Bu hekime bağlı kayıtlar var. Hekimi pasife alabilirsiniz.";

            return RedirectToAction(nameof(Index));
        }

        _context.Veterinarians.Remove(veterinarian);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    
    [HttpGet]
    public async Task<IActionResult> EditHours(int id)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.WorkingHours)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veterinarian == null)
            return NotFound();

        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c => c.Id == veterinarian.ClinicId);

        if (clinic == null)
            return BadRequest("Önce hekimi kliniğe bağlayınız.");

        var model = new VeterinarianHoursViewModel
        {
            VeterinarianId = veterinarian.Id,
            VeterinarianName = veterinarian.FullName
        };

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var saved = veterinarian.WorkingHours
                .FirstOrDefault(h => h.DayOfWeek == day);

            var clinicHour = clinic.WorkingHours
                .FirstOrDefault(h => h.DayOfWeek == day);

            model.WorkingHours.Add(new WeeklyHoursInput
            {
                DayOfWeek = day,
                IsClosed = saved?.IsClosed ?? clinicHour?.IsClosed ?? true,
                MorningStart = saved != null
                    ? saved.MorningStart : clinicHour?.MorningStart,
                MorningEnd = saved != null
                    ? saved.MorningEnd : clinicHour?.MorningEnd,
                AfternoonStart = saved != null
                    ? saved.AfternoonStart : clinicHour?.AfternoonStart,
                AfternoonEnd = saved != null
                    ? saved.AfternoonEnd : clinicHour?.AfternoonEnd
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditHours(
        int id, VeterinarianHoursViewModel model)
    {
        if (id != model.VeterinarianId)
            return NotFound();

        var veterinarian = await _context.Veterinarians
            .Include(v => v.WorkingHours)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veterinarian == null)
            return NotFound();

        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c => c.Id == veterinarian.ClinicId);

        if (clinic == null)
            return BadRequest("Önce hekimi kliniğe bağlayınız.");

        if (model.WorkingHours.Count != 7 ||
            model.WorkingHours.Select(h => h.DayOfWeek)
                .Distinct().Count() != 7 ||
            model.WorkingHours.Any(h => !Enum.IsDefined(h.DayOfWeek)))
        {
            return BadRequest("Haftalık gün bilgileri geçersiz.");
        }

        foreach (var h in model.WorkingHours)
        {
            if (h.IsClosed)
                continue;

            var clinicHour = clinic.WorkingHours
                .FirstOrDefault(c => c.DayOfWeek == h.DayOfWeek);

            if (clinicHour == null || clinicHour.IsClosed ||
                h.MorningStart == null || h.MorningEnd == null ||
                h.AfternoonStart == null || h.AfternoonEnd == null ||
                h.MorningStart >= h.MorningEnd ||
                h.MorningEnd > h.AfternoonStart ||
                h.AfternoonStart >= h.AfternoonEnd)
            {
                ModelState.AddModelError(string.Empty,
                    $"{h.DayOfWeek} için saatleri kontrol ediniz.");
                continue;
            }

            if (clinicHour.MorningStart == null ||
                clinicHour.MorningEnd == null ||
                clinicHour.AfternoonStart == null ||
                clinicHour.AfternoonEnd == null ||
                h.MorningStart < clinicHour.MorningStart ||
                h.MorningEnd > clinicHour.MorningEnd ||
                h.AfternoonStart < clinicHour.AfternoonStart ||
                h.AfternoonEnd > clinicHour.AfternoonEnd)
            {
                ModelState.AddModelError(string.Empty,
                    "Hekim saatleri klinik çalışma saatleri içinde olmalıdır.");
            }
        }

        model.VeterinarianName = veterinarian.FullName;

        if (!ModelState.IsValid)
            return View(model);

        foreach (var input in model.WorkingHours)
        {
            var hour = veterinarian.WorkingHours
                .FirstOrDefault(h => h.DayOfWeek == input.DayOfWeek);

            if (hour == null)
            {
                hour = new VeterinarianWorkingHour
                {
                    VeterinarianId = id,
                    DayOfWeek = input.DayOfWeek
                };

                veterinarian.WorkingHours.Add(hour);
            }

            hour.IsClosed = input.IsClosed;
            hour.MorningStart = input.IsClosed ? null : input.MorningStart;
            hour.MorningEnd = input.IsClosed ? null : input.MorningEnd;
            hour.AfternoonStart = input.IsClosed ? null : input.AfternoonStart;
            hour.AfternoonEnd = input.IsClosed ? null : input.AfternoonEnd;
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
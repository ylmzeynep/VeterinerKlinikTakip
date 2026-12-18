using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;
using VeterinerKlinikTakip.ViewModels;

namespace VeterinerKlinikTakip.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics
            .OrderBy(clinic => clinic.Name)
            .ToListAsync();

        return View(clinics);
    }

    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var clinic = new Clinic
        {
            Name = model.Name.Trim(),
            Address = model.Address.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            IsActive = model.IsActive,

            WorkingHours = model.WorkingHours.Select(hour =>
                new ClinicWorkingHour
                {
                    DayOfWeek = hour.DayOfWeek,
                    IsClosed = hour.IsClosed,
                    MorningStart = hour.IsClosed ? null : hour.MorningStart,
                    MorningEnd = hour.IsClosed ? null : hour.MorningEnd,
                    AfternoonStart = hour.IsClosed ? null : hour.AfternoonStart,
                    AfternoonEnd = hour.IsClosed ? null : hour.AfternoonEnd
                }).ToList()
        };

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
public async Task<IActionResult> Edit(int id)
{
    var clinic = await _context.Clinics
        .Include(c => c.WorkingHours)
        .FirstOrDefaultAsync(c => c.Id == id);

    if (clinic == null)
        return NotFound();

    var model = new ClinicFormViewModel
    {
        Id = clinic.Id,
        Name = clinic.Name,
        Address = clinic.Address,
        PhoneNumber = clinic.PhoneNumber,
        IsActive = clinic.IsActive,
        WorkingHours = clinic.WorkingHours
            .OrderBy(h => h.DayOfWeek)
            .Select(h => new WeeklyHoursInput
            {
                DayOfWeek = h.DayOfWeek,
                IsClosed = h.IsClosed,
                MorningStart = h.MorningStart,
                MorningEnd = h.MorningEnd,
                AfternoonStart = h.AfternoonStart,
                AfternoonEnd = h.AfternoonEnd
            }).ToList()
    };

    return View(model);
}

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        clinic.Name = model.Name.Trim();
        clinic.Address = model.Address.Trim();
        clinic.PhoneNumber = model.PhoneNumber?.Trim();
        clinic.IsActive = model.IsActive;

        foreach (var input in model.WorkingHours)
        {
            var hour = clinic.WorkingHours
                .FirstOrDefault(h => h.DayOfWeek == input.DayOfWeek);

            if (hour == null)
            {
                hour = new ClinicWorkingHour
                {
                    ClinicId = clinic.Id,
                    DayOfWeek = input.DayOfWeek
                };
                clinic.WorkingHours.Add(hour);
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
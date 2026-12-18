using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;

namespace VeterinerKlinikTakip.Controllers;

[Authorize(Roles = "Veterinarian")]
public class VeterinarianAppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinarianAppointmentsController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    private IQueryable<Appointment> GetMyAppointments()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return _context.Appointments.Where(a => false);

        return _context.Appointments.Where(a =>
            a.Veterinarian.IsActive &&
            a.Veterinarian.ApplicationUserId == userId);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var appointments = await GetMyAppointments()
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        string status,
        string? notes)
    {
        string? previousStatus = status switch
        {
            "Onaylandı" => "Bekliyor",
            "Reddedildi" => "Bekliyor",
            "Tamamlandı" => "Onaylandı",
            _ => null
        };

        if (previousStatus == null)
            return BadRequest();

        if (status == "Tamamlandı" &&
            (string.IsNullOrWhiteSpace(notes) ||
             notes.Length > 500))
        {
            TempData["Error"] =
                "Muayene notu giriniz. En fazla 500 karakter olabilir.";

            return RedirectToAction(nameof(Index));
        }

        var query = GetMyAppointments()
            .Where(a => a.Id == id &&
                        a.Status == previousStatus);

        int updated;

        if (status == "Tamamlandı")
        {
            updated = await query.ExecuteUpdateAsync(setters =>
                setters
                    .SetProperty(a => a.Status, status)
                    .SetProperty(a => a.Notes, notes));
        }
        else
        {
            updated = await query.ExecuteUpdateAsync(setters =>
                setters.SetProperty(a => a.Status, status));
        }

        if (updated == 0)
            return NotFound();

        TempData["Success"] = "Randevu güncellendi.";

        return RedirectToAction(nameof(Index));
    }
}
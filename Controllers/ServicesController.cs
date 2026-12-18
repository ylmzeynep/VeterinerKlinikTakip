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

namespace VeterinerKlinikTakip.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Hizmet listesi
    public async Task<IActionResult> Index()
    {
        var services = await _context.Services
            .OrderBy(service => service.Name)
            .ToListAsync();

        return View(services);
    }

    // Hizmet detayları
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var service = await _context.Services.FindAsync(id);

        if (service == null)
            return NotFound();

        return View(service);
    }

    // Hizmet ekleme ekranı
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // Yeni hizmet kaydetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,DurationMinutes,Price,IsActive")]
        Service service)
    {
        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Önce Klinik Yönetimi bölümünden klinik oluşturunuz.");

            return View(service);
        }

        service.ClinicId = clinic.Id;
        ModelState.Remove(nameof(Service.ClinicId));
        ModelState.Remove("Clinic");

        if (!ModelState.IsValid)
            return View(service);

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Hizmet düzenleme ekranı
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var service = await _context.Services.FindAsync(id);

        if (service == null)
            return NotFound();

        return View(service);
    }

    // Hizmet güncelleme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Description,DurationMinutes,Price,IsActive")]
        Service input)
    {
        if (id != input.Id)
            return NotFound();

        var service = await _context.Services.FindAsync(id);

        if (service == null)
            return NotFound();

        var clinic = await _context.Clinics
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Önce Klinik Yönetimi bölümünden klinik oluşturunuz.");

            return View(input);
        }

        service.ClinicId = clinic.Id;
        ModelState.Remove(nameof(Service.ClinicId));
        ModelState.Remove("Clinic");

        if (!ModelState.IsValid)
            return View(input);

        service.Name = input.Name;
        service.Description = input.Description;
        service.DurationMinutes = input.DurationMinutes;
        service.Price = input.Price;
        service.IsActive = input.IsActive;

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Hizmet silme ekranı
    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var service = await _context.Services.FindAsync(id);

        if (service == null)
            return NotFound();

        return View(service);
    }

    // Hizmet silme
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.Services.FindAsync(id);

        if (service == null)
            return NotFound();

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.ServiceId == id);

        if (hasAppointments)
        {
            TempData["ServiceError"] =
                "Bu hizmete bağlı randevular var. Hizmeti düzenleyerek pasife alabilirsiniz.";

            return RedirectToAction(nameof(Index));
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
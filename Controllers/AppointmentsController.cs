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
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AppointmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Appointments
    public async Task<IActionResult> Index()
    {
        var appointments = _context.Appointments
            .Include(appointment => appointment.Pet)
            .Include(appointment => appointment.Service)
            .Include(appointment => appointment.Veterinarian);

        return View(await appointments.ToListAsync());
    }

    // GET: Appointments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var appointment = await _context.Appointments
            .Include(item => item.Pet)
            .Include(item => item.Service)
            .Include(item => item.Veterinarian)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        return View(appointment);
    }

    // GET: Appointments/Create
    public IActionResult Create()
    {
        FillDropdowns();
        return View();
    }

    // POST: Appointments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PetId,VeterinarianId,ServiceId,AppointmentDate")]
        Appointment appointment)
    {
        appointment.Status = "Bekliyor";
        appointment.Notes = null;

        if (ModelState.IsValid &&
            await IsAppointmentValidAsync(appointment, requireFuture: true))
        {
            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        FillDropdowns(
            appointment.PetId,
            appointment.VeterinarianId,
            appointment.ServiceId);

        return View(appointment);
    }

    // GET: Appointments/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var appointment = await _context.Appointments.FindAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        FillDropdowns(
            appointment.PetId,
            appointment.VeterinarianId,
            appointment.ServiceId);

        return View(appointment);
    }

    // POST: Appointments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,PetId,VeterinarianId,ServiceId,AppointmentDate,Status,Notes")]
        Appointment appointment)
    {
        if (id != appointment.Id)
        {
            return NotFound();
        }

        string[] validStatuses =
        {
            "Bekliyor",
            "Onaylandı",
            "Reddedildi",
            "Tamamlandı"
        };

        if (!validStatuses.Contains(appointment.Status))
        {
            ModelState.AddModelError(
                nameof(appointment.Status),
                "Geçerli bir randevu durumu seçiniz.");
        }

        var existingAppointment =
            await _context.Appointments.FindAsync(id);

        if (existingAppointment == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid &&
            await IsAppointmentValidAsync(appointment, id))
        {
            existingAppointment.PetId = appointment.PetId;
            existingAppointment.VeterinarianId = appointment.VeterinarianId;
            existingAppointment.ServiceId = appointment.ServiceId;
            existingAppointment.AppointmentDate = appointment.AppointmentDate;
            existingAppointment.Status = appointment.Status;
            existingAppointment.Notes = appointment.Notes;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        FillDropdowns(
            appointment.PetId,
            appointment.VeterinarianId,
            appointment.ServiceId);

        return View(appointment);
    }

    // GET: Appointments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var appointment = await _context.Appointments
            .Include(item => item.Pet)
            .Include(item => item.Service)
            .Include(item => item.Veterinarian)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        return View(appointment);
    }

    // POST: Appointments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await _context.Appointments.FindAsync(id);

        if (appointment != null)
        {
            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private void FillDropdowns(
        int? selectedPetId = null,
        int? selectedVeterinarianId = null,
        int? selectedServiceId = null)
    {
        ViewData["PetId"] = new SelectList(
            _context.Pets.OrderBy(pet => pet.Name).ToList(),
            "Id",
            "Name",
            selectedPetId);

        ViewData["VeterinarianId"] = new SelectList(
            _context.Veterinarians
                .OrderBy(veterinarian => veterinarian.LastName)
                .ToList(),
            "Id",
            "FullName",
            selectedVeterinarianId);

        ViewData["ServiceId"] = new SelectList(
            _context.Services.OrderBy(service => service.Name).ToList(),
            "Id",
            "Name",
            selectedServiceId);
    }

    private async Task<bool> IsAppointmentValidAsync(
        Appointment appointment,
        int? excludedAppointmentId = null,
        bool requireFuture = false)
    {
        if (requireFuture && appointment.AppointmentDate <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(appointment.AppointmentDate),
                "Randevu tarihi ileri bir tarih ve saat olmalıdır.");
            return false;
        }

        var veterinarian =
            await _context.Veterinarians.FindAsync(appointment.VeterinarianId);

        if (veterinarian == null || !veterinarian.IsActive)
        {
            ModelState.AddModelError(
                nameof(appointment.VeterinarianId),
                "Seçilen veteriner aktif değil veya bulunamadı.");
            return false;
        }

        var service = await _context.Services.FindAsync(appointment.ServiceId);

        if (service == null || !service.IsActive)
        {
            ModelState.AddModelError(
                nameof(appointment.ServiceId),
                "Seçilen hizmet aktif değil veya bulunamadı.");
            return false;
        }

        if (appointment.Status == "Reddedildi")
        {
            return true;
        }

        var start = appointment.AppointmentDate;
        var end = start.AddMinutes(service.DurationMinutes);

        var query = _context.Appointments
            .Include(item => item.Service)
            .Where(item =>
                item.VeterinarianId == appointment.VeterinarianId &&
                item.Status != "Reddedildi" &&
                item.AppointmentDate < end &&
                item.AppointmentDate > start.AddMinutes(-480));

        if (excludedAppointmentId.HasValue)
        {
            query = query.Where(
                item => item.Id != excludedAppointmentId.Value);
        }

        var existingAppointments = await query.ToListAsync();

        bool hasConflict = existingAppointments.Any(item =>
            start < item.AppointmentDate.AddMinutes(
                item.Service.DurationMinutes) &&
            end > item.AppointmentDate);

        if (hasConflict)
        {
            ModelState.AddModelError(
                nameof(appointment.AppointmentDate),
                "Bu veterinerin seçilen saatte hizmet süresini de kapsayan başka bir randevusu var.");
            return false;
        }

        return true;
    }
}
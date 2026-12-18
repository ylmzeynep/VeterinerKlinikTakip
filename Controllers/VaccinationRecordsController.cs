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
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Claims;

namespace VeterinerKlinikTakip.Controllers
{
    [Authorize(Roles = "Admin,Member")]
    public class VaccinationRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VaccinationRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Admin bütün kayıtları, üye yalnızca kendi hayvanlarının kayıtlarını görür.
        public async Task<IActionResult> Index()
        {
            var records = await GetAccessibleRecords()
                .Include(record => record.Pet)
                .Include(record => record.Veterinarian)
                .OrderByDescending(record => record.AdministeredOn)
                .ToListAsync();

            return View(records);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var record = await GetAccessibleRecords()
                .Include(item => item.Pet)
                .Include(item => item.Veterinarian)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (record == null)
            {
                return NotFound();
            }

            return View(record);
        }

        // Admin ve üye aşı kaydı ekleyebilir.
        public IActionResult Create()
        {
            FillDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("PetId,VaccineName,AdministeredOn,NextDueDate,VeterinarianId,Notes")]
            VaccinationRecord record)
        {
            var isAdmin = User.IsInRole("Admin");

            // Üye veteriner seçemez veya kayıt adına veteriner belirtemez.
            if (!isAdmin)
            {
                record.VeterinarianId = null;
                ModelState.Remove(nameof(record.VeterinarianId));
            }

            // Üyenin yalnızca kendi hayvanına kayıt eklemesine izin ver.
            var petIsAccessible = await GetAccessiblePets()
                .AnyAsync(pet => pet.Id == record.PetId);

            if (!petIsAccessible)
            {
                ModelState.AddModelError(
                    nameof(record.PetId),
                    "Bu hayvana aşı kaydı ekleme yetkiniz yok.");
            }

            if (ModelState.IsValid)
            {
                _context.VaccinationRecords.Add(record);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            FillDropdowns(record.PetId, record.VeterinarianId);
            return View(record);
        }

        // Aşı kayıtlarını düzenleme yalnızca Admin'e açık.
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var record = await _context.VaccinationRecords.FindAsync(id);

            if (record == null)
            {
                return NotFound();
            }

            FillDropdowns(record.PetId, record.VeterinarianId);
            return View(record);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,PetId,VaccineName,AdministeredOn,NextDueDate,VeterinarianId,Notes")]
            VaccinationRecord record)
        {
            if (id != record.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(record);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VaccinationRecordExists(record.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            FillDropdowns(record.PetId, record.VeterinarianId);
            return View(record);
        }

        // Aşı kaydını silme yalnızca Admin'e açık.
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var record = await _context.VaccinationRecords
                .Include(item => item.Pet)
                .Include(item => item.Veterinarian)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (record == null)
            {
                return NotFound();
            }

            return View(record);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var record = await _context.VaccinationRecords.FindAsync(id);

            if (record != null)
            {
                _context.VaccinationRecords.Remove(record);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Pet> GetAccessiblePets()
        {
            var pets = _context.Pets.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return pets.Where(pet => false);
                }

                pets = pets.Where(pet => pet.OwnerId == userId);
            }

            return pets;
        }

        private IQueryable<VaccinationRecord> GetAccessibleRecords()
        {
            var records = _context.VaccinationRecords.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return records.Where(record => false);
                }

                records = records.Where(record => record.Pet.OwnerId == userId);
            }

            return records;
        }

        private void FillDropdowns(
            int? selectedPetId = null,
            int? selectedVeterinarianId = null)
        {
            ViewData["PetId"] = new SelectList(
                GetAccessiblePets()
                    .OrderBy(pet => pet.Name)
                    .ToList(),
                "Id",
                "Name",
                selectedPetId);

            if (User.IsInRole("Admin"))
            {
                ViewData["VeterinarianId"] = new SelectList(
                    _context.Veterinarians
                        .Where(veterinarian => veterinarian.IsActive)
                        .OrderBy(veterinarian => veterinarian.LastName)
                        .ToList(),
                    "Id",
                    "FullName",
                    selectedVeterinarianId);
            }
        }

        private bool VaccinationRecordExists(int id)
        {
            return _context.VaccinationRecords.Any(record => record.Id == id);
        }
    }
}
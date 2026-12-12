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

namespace VeterinerKlinikTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VaccinationRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VaccinationRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: VaccinationRecords
        public async Task<IActionResult> Index()
        {
            var records = _context.VaccinationRecords
                .Include(record => record.Pet)
                .Include(record => record.Veterinarian);

            return View(await records.ToListAsync());
        }

        // GET: VaccinationRecords/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var record = await _context.VaccinationRecords
                .Include(record => record.Pet)
                .Include(record => record.Veterinarian)
                .FirstOrDefaultAsync(record => record.Id == id);

            if (record == null)
            {
                return NotFound();
            }

            return View(record);
        }

        // GET: VaccinationRecords/Create
        public IActionResult Create()
        {
            FillDropdowns();
            return View();
        }

        // POST: VaccinationRecords/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Id,PetId,VaccineName,AdministeredOn,NextDueDate,VeterinarianId,Notes")]
            VaccinationRecord record)
        {
            if (ModelState.IsValid)
            {
                _context.Add(record);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            FillDropdowns(record.PetId, record.VeterinarianId);
            return View(record);
        }

        // GET: VaccinationRecords/Edit/5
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

        // POST: VaccinationRecords/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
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

        // GET: VaccinationRecords/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var record = await _context.VaccinationRecords
                .Include(record => record.Pet)
                .Include(record => record.Veterinarian)
                .FirstOrDefaultAsync(record => record.Id == id);

            if (record == null)
            {
                return NotFound();
            }

            return View(record);
        }

        // POST: VaccinationRecords/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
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

        private void FillDropdowns(int? selectedPetId = null, int? selectedVeterinarianId = null)
        {
            ViewData["PetId"] = new SelectList(
                _context.Pets,
                "Id",
                "Name",
                selectedPetId);

            ViewData["VeterinarianId"] = new SelectList(
                _context.Veterinarians,
                "Id",
                "FullName",
                selectedVeterinarianId);
        }

        private bool VaccinationRecordExists(int id)
        {
            return _context.VaccinationRecords.Any(record => record.Id == id);
        }
    }
}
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
using System.Security.Claims;

namespace VeterinerKlinikTakip.Controllers
{
    [Authorize(Roles = "Admin,Member")]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PetsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Admin tüm hayvanları, Member yalnızca kendi hayvanlarını görür.
        public async Task<IActionResult> Index()
        {
            var pets = await GetAccessiblePets()
                .Include(p => p.Owner)
                .ToListAsync();

            return View(pets);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pet = await GetAccessiblePets()
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return NotFound();
            }

            return View(pet);
        }

        public IActionResult Create()
        {
            if (User.IsInRole("Admin"))
            {
                PopulateOwnerList();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Id,Name,Species,Breed,WeightKg,DateOfBirth,Gender,OwnerId")]
            Pet pet)
        {
            if (!User.IsInRole("Admin"))
            {
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(currentUserId))
                {
                    return Challenge();
                }

                pet.OwnerId = currentUserId;
                ModelState.Remove(nameof(Pet.OwnerId));
            }

            if (ModelState.IsValid)
            {
                _context.Pets.Add(pet);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Admin"))
            {
                PopulateOwnerList(pet.OwnerId);
            }

            return View(pet);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pet = await GetAccessiblePets()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return NotFound();
            }

            if (User.IsInRole("Admin"))
            {
                PopulateOwnerList(pet.OwnerId);
            }

            return View(pet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Species,Breed,WeightKg,DateOfBirth,Gender,OwnerId")]
            Pet submittedPet)
        {
            if (id != submittedPet.Id)
            {
                return NotFound();
            }

            var existingPet = await GetAccessiblePets()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (existingPet == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin"))
            {
                // Member hayvanın sahibini değiştiremez.
                submittedPet.OwnerId = existingPet.OwnerId;
                ModelState.Remove(nameof(Pet.OwnerId));
            }

            if (ModelState.IsValid)
            {
                existingPet.Name = submittedPet.Name;
                existingPet.Species = submittedPet.Species;
                existingPet.Breed = submittedPet.Breed;
                existingPet.WeightKg = submittedPet.WeightKg;
                existingPet.DateOfBirth = submittedPet.DateOfBirth;
                existingPet.Gender = submittedPet.Gender;

                if (User.IsInRole("Admin"))
                {
                    existingPet.OwnerId = submittedPet.OwnerId;
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            if (User.IsInRole("Admin"))
            {
                PopulateOwnerList(submittedPet.OwnerId);
            }

            return View(submittedPet);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pet = await GetAccessiblePets()
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return NotFound();
            }

            return View(pet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pet = await GetAccessiblePets()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
            {
                return NotFound();
            }

            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Pet> GetAccessiblePets()
        {
            var pets = _context.Pets.AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                pets = pets.Where(p => p.OwnerId == userId);
            }

            return pets;
        }

        private void PopulateOwnerList(string? selectedOwnerId = null)
        {
            ViewData["OwnerId"] = new SelectList(
                _context.Users
                    .OrderBy(u => u.Email)
                    .ToList(),
                "Id",
                "Email",
                selectedOwnerId);
        }
    }
}
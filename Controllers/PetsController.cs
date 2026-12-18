using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Member")]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var pets = await _context.Pets
                .Where(p => p.OwnerUserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(pets);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var pet = new Pet
            {
                OwnerUserId = userId,
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate?.Date,
                WeightKg = model.WeightKg
            };

            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{pet.Name} başarıyla kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
                return NotFound();

            if (pet.OwnerUserId != userId)
                return Forbid();

            var model = new PetViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                WeightKg = pet.WeightKg
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var userId = _userManager.GetUserId(User);
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
                return NotFound();

            if (pet.OwnerUserId != userId)
                return Forbid();

            pet.Name = model.Name;
            pet.Species = model.Species;
            pet.Breed = model.Breed;
            pet.BirthDate = model.BirthDate?.Date;
            pet.WeightKg = model.WeightKg;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"{pet.Name} bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
                return NotFound();

            if (pet.OwnerUserId != userId)
                return Forbid();

            bool hasAppointments = await _context.Appointments
                .IgnoreQueryFilters()
                .AnyAsync(a => a.PetId == id);

            bool hasVaccinations = await _context.Vaccinations
                .IgnoreQueryFilters()
                .AnyAsync(v => v.PetId == id);

            if (hasAppointments || hasVaccinations)
            {
                TempData["ErrorMessage"] = $"{pet.Name} adına kayıtlı randevu veya aşı bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{pet.Name} kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}

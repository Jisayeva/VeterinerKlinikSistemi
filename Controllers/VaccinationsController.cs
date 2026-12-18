using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class VaccinationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VaccinationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private static TimeZoneInfo GetTurkeyTimeZone()
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "Turkey Standard Time"
                    : "Europe/Istanbul");
        }

        private Task<Clinic?> GetDefaultClinicAsync()
        {
            return _context.Clinics
                .Where(c => c.IsActive)
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();
        }

        private async Task<bool> HasActiveMembershipAsync(string userId, int clinicId)
        {
            if (User.IsInRole("SuperAdmin"))
                return true;

            if (User.IsInRole("ClinicAdmin"))
            {
                return await _context.ClinicMemberships.AnyAsync(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == clinicId &&
                    cm.Role == ClinicRole.ClinicAdmin &&
                    cm.IsActive);
            }

            if (User.IsInRole("Veterinarian"))
            {
                return await _context.ClinicMemberships.AnyAsync(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == clinicId &&
                    cm.Role == ClinicRole.Veterinarian &&
                    cm.IsActive);
            }

            return false;
        }

        // Rol bazlı aşı listesi
        public async Task<IActionResult> Index(int? petId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            IQueryable<Vaccination> query = _context.Vaccinations
                .Include(v => v.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(v => v.Clinic);

            if (User.IsInRole("SuperAdmin"))
            {
                // Tüm aşı kayıtlarını görür
            }
            else if (User.IsInRole("ClinicAdmin"))
            {
                query = query.Where(v =>
                    v.ClinicId.HasValue &&
                    _context.ClinicMemberships.Any(cm =>
                        cm.UserId == userId &&
                        cm.ClinicId == v.ClinicId.Value &&
                        cm.Role == ClinicRole.ClinicAdmin &&
                        cm.IsActive));
            }
            else if (User.IsInRole("Veterinarian"))
            {
                query = query.Where(v =>
                    v.ClinicId.HasValue &&
                    _context.ClinicMemberships.Any(cm =>
                        cm.UserId == userId &&
                        cm.ClinicId == v.ClinicId.Value &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive));
            }
            else if (User.IsInRole("Member"))
            {
                // Üye yalnızca kendi evcil hayvanlarının aşılarını görür
                query = query.Where(v => v.Pet.OwnerUserId == userId);
            }
            else
            {
                return Forbid();
            }

            if (petId.HasValue)
            {
                query = query.Where(v => v.PetId == petId.Value);
            }

            var vaccinations = await query
                .OrderByDescending(v => v.AdministeredDate)
                .ToListAsync();

            return View(vaccinations);
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpGet]
        public async Task<IActionResult> Create(int? petId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için aşı kaydı eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await HasActiveMembershipAsync(userId, defaultClinic.Id))
                return Forbid();

            await LoadPetsDropdownAsync();

            var todayTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, GetTurkeyTimeZone()).Date;
            var model = new VaccinationViewModel
            {
                PetId = petId ?? 0,
                AdministeredDate = todayTr
            };
            return View(model);
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VaccinationViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için aşı kaydı eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await HasActiveMembershipAsync(userId, defaultClinic.Id))
                return Forbid();

            var todayTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, GetTurkeyTimeZone()).Date;
            if (model.AdministeredDate.Date > todayTr)
            {
                ModelState.AddModelError(nameof(model.AdministeredDate),
                    "Aşının yapıldığı tarih gelecekte olamaz.");
            }

            if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date <= model.AdministeredDate.Date)
            {
                ModelState.AddModelError(nameof(model.NextDueDate),
                    "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
            }


            if (!ModelState.IsValid)
            {
                await LoadPetsDropdownAsync();
                return View(model);
            }

            var petExists = await _context.Pets.AnyAsync(p => p.Id == model.PetId);
            if (!petExists)
            {
                ModelState.AddModelError(nameof(model.PetId), "Seçilen evcil hayvan bulunamadı.");
                await LoadPetsDropdownAsync();
                return View(model);
            }

            var vaccination = new Vaccination
            {
                PetId = model.PetId,
                ClinicId = defaultClinic.Id,
                VaccineName = model.VaccineName,
                AdministeredDate = DateTime.SpecifyKind(model.AdministeredDate.Date, DateTimeKind.Utc),
                NextDueDate = model.NextDueDate.HasValue
                    ? DateTime.SpecifyKind(model.NextDueDate.Value.Date, DateTimeKind.Utc)
                    : null,
                Notes = model.Notes
            };

            _context.Vaccinations.Add(vaccination);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{vaccination.VaccineName} aşısı kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vaccination = await _context.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vaccination == null)
                return NotFound();

            if (!User.IsInRole("SuperAdmin") &&
                (!vaccination.ClinicId.HasValue || !await HasActiveMembershipAsync(userId, vaccination.ClinicId.Value)))
                return Forbid();

            ViewBag.PetDisplayName = $"{vaccination.Pet.Name} ({vaccination.Pet.Species})";

            var model = new VaccinationViewModel
            {
                Id = vaccination.Id,
                PetId = vaccination.PetId,
                VaccineName = vaccination.VaccineName,
                AdministeredDate = vaccination.AdministeredDate.Date,
                NextDueDate = vaccination.NextDueDate?.Date,
                Notes = vaccination.Notes
            };

            return View(model);
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VaccinationViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vaccination = await _context.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vaccination == null)
                return NotFound();

            if (!User.IsInRole("SuperAdmin") &&
                (!vaccination.ClinicId.HasValue || !await HasActiveMembershipAsync(userId, vaccination.ClinicId.Value)))
                return Forbid();

            var todayTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, GetTurkeyTimeZone()).Date;
            if (model.AdministeredDate.Date > todayTr)
            {
                ModelState.AddModelError(nameof(model.AdministeredDate),
                    "Aşının yapıldığı tarih gelecekte olamaz.");
            }

            if (model.NextDueDate.HasValue && model.NextDueDate.Value.Date <= model.AdministeredDate.Date)
            {
                ModelState.AddModelError(nameof(model.NextDueDate),
                    "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
            }


            if (!ModelState.IsValid)
            {
                ViewBag.PetDisplayName = $"{vaccination.Pet.Name} ({vaccination.Pet.Species})";
                return View(model);
            }

            // PetId değiştirilmez; mevcut hayvanda kalır
            vaccination.VaccineName = model.VaccineName;
            vaccination.AdministeredDate = DateTime.SpecifyKind(model.AdministeredDate.Date, DateTimeKind.Utc);
            vaccination.NextDueDate = model.NextDueDate.HasValue
                ? DateTime.SpecifyKind(model.NextDueDate.Value.Date, DateTimeKind.Utc)
                : null;
            vaccination.Notes = model.Notes;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{vaccination.VaccineName} kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vaccination = await _context.Vaccinations.FirstOrDefaultAsync(v => v.Id == id);
            if (vaccination == null)
                return NotFound();

            if (!User.IsInRole("SuperAdmin") &&
                (!vaccination.ClinicId.HasValue || !await HasActiveMembershipAsync(userId, vaccination.ClinicId.Value)))
                return Forbid();

            _context.Vaccinations.Remove(vaccination);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{vaccination.VaccineName} kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadPetsDropdownAsync()
        {
            var pets = await _context.Pets
                .Include(p => p.Owner)
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    DisplayName = $"{p.Name} ({p.Species}) - {p.Owner.FirstName} {p.Owner.LastName}"
                })
                .ToListAsync();

            ViewBag.Pets = new SelectList(pets, "Id", "DisplayName");
        }
    }
}

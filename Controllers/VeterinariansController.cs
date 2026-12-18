using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "SuperAdmin,ClinicAdmin")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinariansController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private Task<Clinic?> GetDefaultClinicAsync()
        {
            return _context.Clinics
                .Where(c => c.IsActive)
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();
        }

        private async Task<bool> IsAuthorizedForClinicAsync(string userId, int clinicId)
        {
            if (User.IsInRole("SuperAdmin"))
                return true;

            return await _context.ClinicMemberships.AnyAsync(cm =>
                cm.UserId == userId &&
                cm.ClinicId == clinicId &&
                cm.Role == ClinicRole.ClinicAdmin &&
                cm.IsActive);
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var membershipsQuery = _context.ClinicMemberships
                .Where(cm => cm.Role == ClinicRole.Veterinarian);

            if (!User.IsInRole("SuperAdmin"))
            {
                membershipsQuery = membershipsQuery.Where(cm =>
                    _context.ClinicMemberships.Any(admin =>
                        admin.UserId == userId &&
                        admin.ClinicId == cm.ClinicId &&
                        admin.Role == ClinicRole.ClinicAdmin &&
                        admin.IsActive));
            }

            var rawList = await (
    from cm in membershipsQuery
    join v in _context.Veterinarians on cm.UserId equals v.UserId
    select new
    {
        v.Id,
        MembershipId = cm.Id,
        cm.User.FirstName,
        cm.User.LastName,
        Email = cm.User.Email ?? string.Empty,
        ClinicName = cm.Clinic.Name,
        v.Specialization,
        v.LicenseNumber,
        cm.WorkStartTime,
        cm.WorkEndTime,
        VetIsActive = v.IsActive,
        MembershipIsActive = cm.IsActive
    }
).ToListAsync();

            var list = rawList
                .Select(x => new VeterinarianListItemViewModel
                {
                    Id = x.Id,
                    MembershipId = x.MembershipId,
                    FullName = $"Dr. {x.FirstName} {x.LastName}",
                    Email = x.Email,
                    ClinicName = x.ClinicName,
                    Specialization = x.Specialization,
                    LicenseNumber = x.LicenseNumber,
                    WorkStartTime = x.WorkStartTime,
                    WorkEndTime = x.WorkEndTime,
                    IsActive = x.VetIsActive && x.MembershipIsActive
                })
                .OrderByDescending(x => x.IsActive)
                .ThenBy(x => x.FullName)
                .ToList();

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için veteriner eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await IsAuthorizedForClinicAsync(userId, defaultClinic.Id))
                return Forbid();

            ViewBag.ClinicName = defaultClinic.Name;
            return View(new VeterinarianCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için veteriner eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await IsAuthorizedForClinicAsync(userId, defaultClinic.Id))
                return Forbid();

            ViewBag.ClinicName = defaultClinic.Name;

            if (model.WorkStartTime >= model.WorkEndTime)
            {
                ModelState.AddModelError(nameof(model.WorkEndTime),
                    "Mesai bitiş saati, başlangıç saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kullanımda.");
                return View(model);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Veterinarian");
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            var vet = new Veterinarian
            {
                UserId = user.Id,
                Specialization = model.Specialization,
                LicenseNumber = model.LicenseNumber,
                Biography = model.Biography,
                IsActive = model.IsActive
            };

            var membership = new ClinicMembership
            {
                UserId = user.Id,
                ClinicId = defaultClinic.Id,
                Role = ClinicRole.Veterinarian,
                WorkStartTime = model.WorkStartTime,
                WorkEndTime = model.WorkEndTime,
                IsActive = model.IsActive,
                AssignedAt = DateTime.UtcNow
            };

            _context.Veterinarians.Add(vet);
            _context.ClinicMemberships.Add(membership);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = $"Dr. {user.FirstName} {user.LastName} sisteme eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, int membershipId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            var membership = await _context.ClinicMemberships
                .FirstOrDefaultAsync(cm =>
                    cm.Id == membershipId &&
                    cm.Role == ClinicRole.Veterinarian);

            if (vet == null || membership == null || vet.UserId != membership.UserId)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, membership.ClinicId))
                return Forbid();

            var model = new VeterinarianEditViewModel
            {
                Id = vet.Id,
                MembershipId = membership.Id,
                FirstName = vet.User.FirstName,
                LastName = vet.User.LastName,
                Email = vet.User.Email ?? string.Empty,
                Specialization = vet.Specialization,
                LicenseNumber = vet.LicenseNumber,
                Biography = vet.Biography,
                WorkStartTime = membership.WorkStartTime ?? new TimeSpan(9, 0, 0),
                WorkEndTime = membership.WorkEndTime ?? new TimeSpan(18, 0, 0),
                IsActive = User.IsInRole("SuperAdmin") ? (vet.IsActive && membership.IsActive) : membership.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            var membership = await _context.ClinicMemberships
                .FirstOrDefaultAsync(cm =>
                    cm.Id == model.MembershipId &&
                    cm.Role == ClinicRole.Veterinarian);

            if (vet == null || membership == null || vet.UserId != membership.UserId)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, membership.ClinicId))
                return Forbid();

            bool isSuperAdmin = User.IsInRole("SuperAdmin");

            if (!isSuperAdmin)
            {
                ModelState.Remove(nameof(model.FirstName));
                ModelState.Remove(nameof(model.LastName));
                ModelState.Remove(nameof(model.Specialization));
                ModelState.Remove(nameof(model.LicenseNumber));
                ModelState.Remove(nameof(model.Biography));
            }

            if (model.WorkStartTime >= model.WorkEndTime)
            {
                ModelState.AddModelError(nameof(model.WorkEndTime),
                    "Mesai bitiş saati, başlangıç saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                model.Email = vet.User.Email ?? string.Empty;
                if (!isSuperAdmin)
                {
                    model.FirstName = vet.User.FirstName;
                    model.LastName = vet.User.LastName;
                    model.Specialization = vet.Specialization;
                    model.LicenseNumber = vet.LicenseNumber;
                    model.Biography = vet.Biography;
                }
                return View(model);
            }

            if (isSuperAdmin)
            {
                vet.User.FirstName = model.FirstName;
                vet.User.LastName = model.LastName;
                vet.Specialization = model.Specialization;
                vet.LicenseNumber = model.LicenseNumber;
                vet.Biography = model.Biography;
                vet.IsActive = model.IsActive;
            }

            membership.WorkStartTime = model.WorkStartTime;
            membership.WorkEndTime = model.WorkEndTime;
            membership.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Dr. {vet.User.FirstName} {vet.User.LastName} bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int membershipId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            var membership = await _context.ClinicMemberships
                .FirstOrDefaultAsync(cm =>
                    cm.Id == membershipId &&
                    cm.Role == ClinicRole.Veterinarian);

            if (vet == null || membership == null || vet.UserId != membership.UserId)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, membership.ClinicId))
                return Forbid();

            membership.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Dr. {vet.User.FirstName} {vet.User.LastName} ilgili klinikte pasife alındı.";

            return RedirectToAction(nameof(Index));
        }
    }
}

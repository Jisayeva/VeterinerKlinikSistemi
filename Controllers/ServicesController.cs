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
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ServicesController(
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

            IQueryable<Service> query = _context.Services
                .IgnoreQueryFilters()
                .Include(s => s.Clinic);

            if (!User.IsInRole("SuperAdmin"))
            {
                query = query.Where(s => _context.ClinicMemberships.Any(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == s.ClinicId &&
                    cm.Role == ClinicRole.ClinicAdmin &&
                    cm.IsActive));
            }

            var services = await query
                .OrderByDescending(s => s.IsActive)
                .ThenBy(s => s.Name)
                .ToListAsync();

            return View(services);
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
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için hizmet eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await IsAuthorizedForClinicAsync(userId, defaultClinic.Id))
                return Forbid();

            ViewBag.ClinicName = defaultClinic.Name;
            return View(new ServiceViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için hizmet eklenemiyor.";
                return RedirectToAction(nameof(Index));
            }

            if (!await IsAuthorizedForClinicAsync(userId, defaultClinic.Id))
                return Forbid();

            if (!ModelState.IsValid)
            {
                ViewBag.ClinicName = defaultClinic.Name;
                return View(model);
            }

            var service = new Service
            {
                ClinicId = defaultClinic.Id,
                Name = model.Name,
                Description = model.Description,
                DurationMinutes = model.DurationMinutes,
                Price = model.Price,
                IsActive = model.IsActive
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{service.Name} hizmeti eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var service = await _context.Services
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, service.ClinicId))
                return Forbid();

            var model = new ServiceViewModel
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                IsActive = service.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var service = await _context.Services
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, service.ClinicId))
                return Forbid();

            if (!ModelState.IsValid)
                return View(model);

            service.Name = model.Name;
            service.Description = model.Description;
            service.DurationMinutes = model.DurationMinutes;
            service.Price = model.Price;
            service.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{service.Name} hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var service = await _context.Services
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            if (!await IsAuthorizedForClinicAsync(userId, service.ClinicId))
                return Forbid();

            bool hasAppointments = await _context.Appointments
                .IgnoreQueryFilters()
                .AnyAsync(a => a.ServiceId == id);

            if (hasAppointments)
            {
                service.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{service.Name} hizmetine ait randevular bulunduğu için silinmedi, pasif duruma alındı.";
            }
            else
            {
                _context.Services.Remove(service);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{service.Name} hizmeti silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

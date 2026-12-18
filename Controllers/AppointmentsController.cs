using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppointmentService _appointmentService;

        public AppointmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            AppointmentService appointmentService)
        {
            _context = context;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        private Task<Clinic?> GetDefaultClinicAsync()
        {
            return _context.Clinics
                .Where(c => c.IsActive)
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();
        }

        // Rol bazlı randevu listesi
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            IQueryable<Appointment> query = _context.Appointments.IgnoreQueryFilters();

            if (User.IsInRole("SuperAdmin"))
            {
                // Tüm randevuları görür
            }
            else if (User.IsInRole("ClinicAdmin"))
            {
                query = query.Where(a => _context.ClinicMemberships.Any(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == a.ClinicId &&
                    cm.Role == ClinicRole.ClinicAdmin &&
                    cm.IsActive));
            }
            else if (User.IsInRole("Veterinarian"))
            {
                query = query.Where(a =>
                    a.Veterinarian.UserId == userId &&
                    _context.ClinicMemberships.Any(cm =>
                        cm.UserId == userId &&
                        cm.ClinicId == a.ClinicId &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive));
            }
            else if (User.IsInRole("Member"))
            {
                query = query.Where(a => a.Pet.OwnerUserId == userId);
            }
            else
            {
                return Forbid();
            }

            var appointments = await query
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Veterinarian)
                    .ThenInclude(v => v.User)
                .Include(a => a.Service)
                .Include(a => a.ExaminationRecord)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }

        [Authorize(Roles = "Member")]
        [HttpGet]
        public async Task<IActionResult> Create(int? serviceId = null)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için randevu oluşturulamıyor.";
                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(userId, defaultClinic.Id);
            ViewBag.DefaultClinicName = defaultClinic.Name;

            var turkeyNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, AppointmentService.GetTurkeyTimeZone());
            var model = new AppointmentCreateViewModel
            {
                AppointmentDate = turkeyNow.Date.AddDays(1).AddHours(10)
            };

            if (serviceId.HasValue)
            {
                bool isValidService = await _context.Services
                    .IgnoreQueryFilters()
                    .AnyAsync(s => s.Id == serviceId.Value && s.ClinicId == defaultClinic.Id && s.IsActive);

                if (isValidService)
                    model.ServiceId = serviceId.Value;
            }

            return View(model);
        }

        [Authorize(Roles = "Member")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var defaultClinic = await GetDefaultClinicAsync();
            if (defaultClinic == null)
            {
                TempData["ErrorMessage"] = "Sistemde aktif bir klinik bulunamadığı için randevu oluşturulamıyor.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.DefaultClinicName = defaultClinic.Name;

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(userId, defaultClinic.Id);
                return View(model);
            }

            var result = await _appointmentService.CreateAppointmentAsync(
                userId,
                model.PetId,
                model.ServiceId,
                model.VeterinarianId,
                model.AppointmentDate,
                model.OwnerNotes,
                defaultClinic.Id);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await LoadDropdownsAsync(userId, defaultClinic.Id);
                return View(model);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Member")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var appointment = await _context.Appointments
                .IgnoreQueryFilters()
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            if (appointment.Pet.OwnerUserId != userId)
                return Forbid();

            if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Confirmed)
            {
                TempData["ErrorMessage"] = "Bu randevu iptal edilemez.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var appointment = await _context.Appointments
                .IgnoreQueryFilters()
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
                return NotFound();

            if (User.IsInRole("SuperAdmin"))
            {
                // Tüm kliniklerde işlem yapabilir
            }
            else if (User.IsInRole("ClinicAdmin"))
            {
                bool isAuthorizedAdmin = await _context.ClinicMemberships.AnyAsync(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == appointment.ClinicId &&
                    cm.Role == ClinicRole.ClinicAdmin &&
                    cm.IsActive);

                if (!isAuthorizedAdmin)
                    return Forbid();
            }
            else if (User.IsInRole("Veterinarian"))
            {
                bool isAuthorizedVet =
                    appointment.Veterinarian.UserId == userId &&
                    await _context.ClinicMemberships.AnyAsync(cm =>
                        cm.UserId == userId &&
                        cm.ClinicId == appointment.ClinicId &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive);

                if (!isAuthorizedVet)
                    return Forbid();
            }
            else
            {
                return Forbid();
            }

            bool isValidTransition =
                (appointment.Status == AppointmentStatus.Pending &&
                    (status == AppointmentStatus.Confirmed || status == AppointmentStatus.Rejected)) ||
                (appointment.Status == AppointmentStatus.Confirmed &&
                    (status == AppointmentStatus.Completed || status == AppointmentStatus.Cancelled));

            if (!isValidTransition)
            {
                TempData["ErrorMessage"] = "Geçersiz randevu durum geçişi.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Randevu durumu güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadDropdownsAsync(string userId, int clinicId)
        {
            ViewBag.Pets = new SelectList(
                await _context.Pets
                    .Where(p => p.OwnerUserId == userId)
                    .OrderBy(p => p.Name)
                    .ToListAsync(),
                "Id", "Name");

            var vets = await _context.Veterinarians
                .Include(v => v.User)
                .Where(v =>
                    v.IsActive &&
                    _context.ClinicMemberships.Any(cm =>
                        cm.UserId == v.UserId &&
                        cm.ClinicId == clinicId &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive))
                .OrderBy(v => v.User.FirstName)
                .Select(v => new
                {
                    v.Id,
                    DisplayName = $"Dr. {v.User.FirstName} {v.User.LastName} - {v.Specialization}"
                })
                .ToListAsync();

            ViewBag.Veterinarians = new SelectList(vets, "Id", "DisplayName");

            var services = await _context.Services
                .IgnoreQueryFilters()
                .Where(s => s.ClinicId == clinicId && s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    s.Id,
                    DisplayName = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:0.##} TL)"
                })
                .ToListAsync();

            ViewBag.Services = new SelectList(services, "Id", "DisplayName");
        }
    }
}

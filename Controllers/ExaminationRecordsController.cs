using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class ExaminationRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExaminationRecordsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpGet]
        public async Task<IActionResult> Create(int appointmentId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var appointment = await _context.Appointments
                .IgnoreQueryFilters()
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.ExaminationRecord)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return NotFound();

            if (!await CanWriteAsync(userId, appointment))
                return Forbid();

            if (appointment.Status != AppointmentStatus.Completed)
            {
                TempData["ErrorMessage"] = "Yalnızca tamamlanmış randevular için muayene kaydı girilebilir.";
                return RedirectToAction("Index", "Appointments");
            }

            if (appointment.ExaminationRecord != null)
                return RedirectToAction(nameof(Details), new { id = appointment.ExaminationRecord.Id });

            ViewBag.PetName = appointment.Pet.Name;
            return View(new ExaminationRecordViewModel { AppointmentId = appointmentId });
        }

        [Authorize(Roles = "SuperAdmin,ClinicAdmin,Veterinarian")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExaminationRecordViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var appointment = await _context.Appointments
                .IgnoreQueryFilters()
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.ExaminationRecord)
                .FirstOrDefaultAsync(a => a.Id == model.AppointmentId);

            if (appointment == null)
                return NotFound();

            if (!await CanWriteAsync(userId, appointment))
                return Forbid();

            if (appointment.Status != AppointmentStatus.Completed)
            {
                TempData["ErrorMessage"] = "Yalnızca tamamlanmış randevular için muayene kaydı girilebilir.";
                return RedirectToAction("Index", "Appointments");
            }

            if (appointment.ExaminationRecord != null)
                return RedirectToAction(nameof(Details), new { id = appointment.ExaminationRecord.Id });

            var turkeyTz = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "Turkey Standard Time" : "Europe/Istanbul");
            var todayTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, turkeyTz).Date;

            if (model.FollowUpDate.HasValue && model.FollowUpDate.Value.Date < todayTr)
            {
                ModelState.AddModelError(nameof(model.FollowUpDate), "Kontrol tarihi bugünden eski olamaz.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.PetName = appointment.Pet.Name;
                return View(model);
            }

            var record = new ExaminationRecord
            {
                ClinicId = appointment.ClinicId,
                AppointmentId = appointment.Id,
                Diagnosis = model.Diagnosis,
                Treatment = model.Treatment ?? string.Empty,
                Prescription = model.Prescription,
                FollowUpDate = model.FollowUpDate.HasValue
                    ? DateTime.SpecifyKind(model.FollowUpDate.Value.Date, DateTimeKind.Utc)
                    : null,
                CreatedAt = DateTime.UtcNow
            };

            _context.ExaminationRecords.Add(record);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Muayene kaydı başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Details), new { id = record.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var record = await _context.ExaminationRecords
                .IgnoreQueryFilters()
                .Include(e => e.Clinic)
                .Include(e => e.Appointment)
                    .ThenInclude(a => a.Pet)
                        .ThenInclude(p => p.Owner)
                .Include(e => e.Appointment)
                    .ThenInclude(a => a.Veterinarian)
                        .ThenInclude(v => v.User)
                .Include(e => e.Appointment)
                    .ThenInclude(a => a.Service)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (record == null)
                return NotFound();

            bool canRead =
                await CanWriteAsync(userId, record.Appointment) ||
                (User.IsInRole("Member") && record.Appointment.Pet.OwnerUserId == userId);

            if (!canRead)
                return Forbid();

            return View(record);
        }

        private async Task<bool> CanWriteAsync(string userId, Appointment appointment)
        {
            if (User.IsInRole("SuperAdmin"))
                return true;

            if (User.IsInRole("ClinicAdmin"))
            {
                return await _context.ClinicMemberships.AnyAsync(cm =>
                    cm.UserId == userId &&
                    cm.ClinicId == appointment.ClinicId &&
                    cm.Role == ClinicRole.ClinicAdmin &&
                    cm.IsActive);
            }

            if (User.IsInRole("Veterinarian"))
            {
                return appointment.Veterinarian.UserId == userId &&
                    await _context.ClinicMemberships.AnyAsync(cm =>
                        cm.UserId == userId &&
                        cm.ClinicId == appointment.ClinicId &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive);
            }

            return false;
        }
    }
}

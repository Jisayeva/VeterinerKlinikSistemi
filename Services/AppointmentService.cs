using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Services
{
    public record CreateAppointmentResult(bool Succeeded, string Message, int? AppointmentId = null);

    public class AppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public static TimeZoneInfo GetTurkeyTimeZone()
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "Turkey Standard Time" : "Europe/Istanbul");
        }

        public async Task<CreateAppointmentResult> CreateAppointmentAsync(
            string ownerUserId,
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime localAppointmentDate,
            string? ownerNotes = null,
            int? clinicId = null)
        {
            var clinicQuery = _context.Clinics.Where(c => c.IsActive);
            var clinic = clinicId.HasValue
                ? await clinicQuery.FirstOrDefaultAsync(c => c.Id == clinicId.Value)
                : await clinicQuery.OrderBy(c => c.Id).FirstOrDefaultAsync();

            if (clinic == null)
                return new CreateAppointmentResult(false, "Sistemde aktif bir klinik bulunamadı.");

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerUserId == ownerUserId);
            if (pet == null)
                return new CreateAppointmentResult(false, "Seçilen evcil hayvan bulunamadı veya size ait değil.");

            var service = await _context.Services
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == serviceId && s.ClinicId == clinic.Id && s.IsActive);
            if (service == null)
                return new CreateAppointmentResult(false, "Seçilen hizmet bu klinikte aktif değil.");

            if (service.DurationMinutes <= 0)
                return new CreateAppointmentResult(false, "Hizmet süresi geçersiz.");

            var vetMembership = await _context.Veterinarians
                .Where(v => v.Id == veterinarianId && v.IsActive)
                .Join(
                    _context.ClinicMemberships.Where(cm =>
                        cm.ClinicId == clinic.Id &&
                        cm.Role == ClinicRole.Veterinarian &&
                        cm.IsActive),
                    v => v.UserId,
                    cm => cm.UserId,
                    (v, cm) => new { v.Id, cm.WorkStartTime, cm.WorkEndTime })
                .FirstOrDefaultAsync();

            if (vetMembership == null)
                return new CreateAppointmentResult(false, "Seçilen veteriner bu klinikte aktif değil.");

            if (!vetMembership.WorkStartTime.HasValue || !vetMembership.WorkEndTime.HasValue ||
                vetMembership.WorkStartTime.Value >= vetMembership.WorkEndTime.Value)
            {
                return new CreateAppointmentResult(false, "Seçilen veterinerin çalışma saatleri eksik veya hatalı.");
            }

            var localStart = DateTime.SpecifyKind(localAppointmentDate, DateTimeKind.Unspecified);
            var localEnd = localStart.AddMinutes(service.DurationMinutes);

            if (localStart.Date != localEnd.Date ||
                localStart.TimeOfDay < vetMembership.WorkStartTime.Value ||
                localEnd.TimeOfDay > vetMembership.WorkEndTime.Value)
            {
                return new CreateAppointmentResult(false,
                    $"Seçilen veteriner yalnızca {vetMembership.WorkStartTime.Value:hh\\:mm} - {vetMembership.WorkEndTime.Value:hh\\:mm} saatleri arasında çalışmaktadır (hizmet süresi {service.DurationMinutes} dk).");
            }

            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, GetTurkeyTimeZone());
            if (startUtc <= DateTime.UtcNow)
                return new CreateAppointmentResult(false, "Geçmiş bir tarih veya saate randevu alınamaz.");

            var endUtc = startUtc.AddMinutes(service.DurationMinutes);

            bool hasConflict = await _context.Appointments
                .IgnoreQueryFilters()
                .AnyAsync(a =>
                    a.VeterinarianId == veterinarianId &&
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled &&
                    a.AppointmentDate < endUtc &&
                    a.EndDate > startUtc);

            if (hasConflict)
                return new CreateAppointmentResult(false,
                    "Seçtiğiniz veteriner hekim bu tarih ve saat aralığında dolu. Lütfen farklı bir saat seçiniz.");

            var appointment = new Appointment
            {
                ClinicId = clinic.Id,
                PetId = petId,
                VeterinarianId = veterinarianId,
                ServiceId = serviceId,
                AppointmentDate = startUtc,
                EndDate = endUtc,
                Status = AppointmentStatus.Pending,
                OwnerNotes = ownerNotes
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return new CreateAppointmentResult(true, "Randevu talebiniz Bekliyor durumunda oluşturuldu.", appointment.Id);
        }
    }
}

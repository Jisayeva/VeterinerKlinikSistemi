using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Dtos;

namespace VeterinerKlinikSistemi.Services
{
    public class ClinicQueryService
    {
        private readonly ApplicationDbContext _context;

        public ClinicQueryService(ApplicationDbContext context)
        {
            _context = context;
        }

        private static TimeZoneInfo GetTurkeyTimeZone()
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "Turkey Standard Time"
                    : "Europe/Istanbul");
        }

        public async Task<List<ServiceDto>> GetActiveServicesAsync(int? clinicId = null)
        {
            var query = _context.Services
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.IsActive && s.Clinic.IsActive);

            if (clinicId.HasValue)
                query = query.Where(s => s.ClinicId == clinicId.Value);

            return await query
                .OrderBy(s => s.Clinic.Name)
                .ThenBy(s => s.Name)
                .Select(s => new ServiceDto(
                    s.Id,
                    s.ClinicId,
                    s.Clinic.Name,
                    s.Name,
                    s.Description,
                    s.DurationMinutes,
                    s.Price))
                .ToListAsync();
        }

        public async Task<List<VeterinarianDto>> GetActiveVeterinariansAsync(int? clinicId = null)
        {
            var query = _context.ClinicMemberships
                .AsNoTracking()
                .Where(cm => cm.Role == ClinicRole.Veterinarian && cm.IsActive && cm.Clinic.IsActive);

            if (clinicId.HasValue)
                query = query.Where(cm => cm.ClinicId == clinicId.Value);

            var rawList = await (
                from cm in query
                join v in _context.Veterinarians.AsNoTracking() on cm.UserId equals v.UserId
                where v.IsActive
                select new
                {
                    v.Id,
                    cm.ClinicId,
                    ClinicName = cm.Clinic.Name,
                    cm.User.FirstName,
                    cm.User.LastName,
                    v.Specialization,
                    cm.WorkStartTime,
                    cm.WorkEndTime
                }
            ).ToListAsync();

            return rawList
                .Select(x => new VeterinarianDto(
                    x.Id,
                    x.ClinicId,
                    x.ClinicName,
                    $"Dr. {x.FirstName} {x.LastName}",
                    x.Specialization,
                    x.WorkStartTime?.ToString(@"hh\:mm"),
                    x.WorkEndTime?.ToString(@"hh\:mm")))
                .OrderBy(x => x.FullName)
                .ToList();
        }

        public async Task<List<UpcomingVaccinationDto>> GetUpcomingVaccinationsAsync(string ownerUserId, int days = 30)
        {
            var turkeyTz = GetTurkeyTimeZone();
            var todayTr = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, turkeyTz).Date;
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(todayTr, turkeyTz);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(todayTr.AddDays(Math.Clamp(days, 1, 365)), turkeyTz);

            return await _context.Vaccinations
                .AsNoTracking()
                .Where(v =>
                    v.Pet.OwnerUserId == ownerUserId &&
                    v.NextDueDate.HasValue &&
                    v.NextDueDate.Value >= startUtc &&
                    v.NextDueDate.Value < endUtc)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new UpcomingVaccinationDto(
                    v.Id,
                    v.PetId,
                    v.Pet.Name,
                    v.VaccineName,
                    v.AdministeredDate,
                    v.NextDueDate!.Value,
                    v.Clinic != null ? v.Clinic.Name : null))
                .ToListAsync();
        }

        public async Task<List<AppointmentSummaryDto>> GetAppointmentsForOwnerAsync(string ownerUserId)
        {
            var turkeyTz = GetTurkeyTimeZone();

            var rawList = await _context.Appointments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(a => a.Pet.OwnerUserId == ownerUserId)
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new
                {
                    a.Id,
                    PetName = a.Pet.Name,
                    VetFirstName = a.Veterinarian.User.FirstName,
                    VetLastName = a.Veterinarian.User.LastName,
                    ServiceName = a.Service.Name,
                    a.AppointmentDate,
                    a.EndDate,
                    a.Status
                })
                .ToListAsync();

            return rawList
                .Select(a => new AppointmentSummaryDto(
                    a.Id,
                    a.PetName,
                    $"Dr. {a.VetFirstName} {a.VetLastName}",
                    a.ServiceName,
                    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(a.AppointmentDate, DateTimeKind.Utc), turkeyTz),
                    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(a.EndDate, DateTimeKind.Utc), turkeyTz),
                    a.Status.ToString()))
                .ToList();
        }

        public async Task<List<object>> GetAvailableSlotsAsync(int serviceId, DateTime date, int? clinicId = null)
        {
            var serviceQuery = _context.Services
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.Id == serviceId && s.IsActive && s.Clinic.IsActive);

            if (clinicId.HasValue)
                serviceQuery = serviceQuery.Where(s => s.ClinicId == clinicId.Value);

            var service = await serviceQuery.FirstOrDefaultAsync();
            if (service == null)
                return new List<object>();

            var turkeyTz = GetTurkeyTimeZone();
            var targetDate = date.Date;
            var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(targetDate, DateTimeKind.Unspecified), turkeyTz);
            var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(targetDate.AddDays(1), DateTimeKind.Unspecified), turkeyTz);

            var vets = await (
                from cm in _context.ClinicMemberships.AsNoTracking()
                join v in _context.Veterinarians.AsNoTracking() on cm.UserId equals v.UserId
                where cm.ClinicId == service.ClinicId &&
                      cm.Role == ClinicRole.Veterinarian &&
                      cm.IsActive &&
                      v.IsActive &&
                      cm.WorkStartTime.HasValue &&
                      cm.WorkEndTime.HasValue
                select new
                {
                    v.Id,
                    cm.User.FirstName,
                    cm.User.LastName,
                    Start = cm.WorkStartTime!.Value,
                    End = cm.WorkEndTime!.Value
                }
            ).ToListAsync();

            var booked = await _context.Appointments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(a =>
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled &&
                    a.AppointmentDate < dayEndUtc &&
                    a.EndDate > dayStartUtc)
                .Select(a => new { a.VeterinarianId, a.AppointmentDate, a.EndDate })
                .ToListAsync();

            var results = new List<object>();
            var nowUtc = DateTime.UtcNow;

            foreach (var vet in vets)
            {
                var available = new List<string>();
                for (var t = vet.Start; t.Add(TimeSpan.FromMinutes(service.DurationMinutes)) <= vet.End; t = t.Add(TimeSpan.FromMinutes(30)))
                {
                    var slotStartLocal = targetDate.Add(t);
                    var slotStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(slotStartLocal, DateTimeKind.Unspecified), turkeyTz);
                    var slotEndUtc = slotStartUtc.AddMinutes(service.DurationMinutes);

                    if (slotStartUtc <= nowUtc)
                        continue;

                    bool conflict = booked.Any(b =>
                        b.VeterinarianId == vet.Id &&
                        b.AppointmentDate < slotEndUtc &&
                        b.EndDate > slotStartUtc);

                    if (!conflict)
                        available.Add(slotStartLocal.ToString("HH:mm"));
                }

                results.Add(new
                {
                    veterinarianId = vet.Id,
                    veterinarianName = $"Dr. {vet.FirstName} {vet.LastName}",
                    date = targetDate.ToString("yyyy-MM-dd"),
                    availableSlots = available
                });
            }

            return results;
        }
    }
}

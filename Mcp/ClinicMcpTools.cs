using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Dtos;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class ClinicMcpTools
    {
        private readonly ClinicQueryService _queryService;
        private readonly AppointmentService _appointmentService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ClinicMcpTools(
            ClinicQueryService queryService,
            AppointmentService appointmentService,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _queryService = queryService;
            _appointmentService = appointmentService;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        [McpServerTool]
        [Description("Aktif klinik hizmetlerini, sürelerini (dakika) ve ücretlerini (TL) listeler. İsteğe bağlı olarak clinicId ile filtrelenebilir.")]
        public async Task<List<ServiceDto>> GetActiveServices(
            [Description("Opsiyonel klinik ID filtresi")] int? clinicId = null)
        {
            return await _queryService.GetActiveServicesAsync(clinicId);
        }

        [McpServerTool]
        [Description("Aktif veteriner hekimleri, uzmanlık alanlarını ve çalışma saatlerini listeler. İsteğe bağlı olarak clinicId ile filtrelenebilir.")]
        public async Task<List<VeterinarianDto>> GetActiveVeterinarians(
            [Description("Opsiyonel klinik ID filtresi")] int? clinicId = null)
        {
            return await _queryService.GetActiveVeterinariansAsync(clinicId);
        }

        [McpServerTool]
        [Description("Belirtilen hizmet ve tarih (YYYY-MM-DD) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
        public async Task<List<object>> GetAvailableSlots(
            [Description("Hizmet ID")] int serviceId,
            [Description("Tarih (YYYY-MM-DD formatında)")] string date,
            [Description("Opsiyonel klinik ID filtresi")] int? clinicId = null)
        {
            if (!DateTime.TryParseExact(
                    date,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate))
            {
                return new List<object>();
            }

            return await _queryService.GetAvailableSlotsAsync(serviceId, parsedDate, clinicId);
        }

        [McpServerTool]
        [Description("Giriş yapmış üye için 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma veya mesai dışı durumlarda nedenini açıklar.")]
        public async Task<CreateAppointmentResult> CreateAppointment(
            [Description("Üyeye ait evcil hayvan ID")] int petId,
            [Description("Hizmet ID")] int serviceId,
            [Description("Veteriner hekim ID")] int veterinarianId,
            [Description("Randevu tarih ve saati (ör. 2026-12-20T10:30)")] string appointmentDate,
            [Description("Opsiyonel üye notu")] string? ownerNotes = null)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user != null ? _userManager.GetUserId(user) : null;

            if (string.IsNullOrEmpty(userId))
                return new CreateAppointmentResult(false, "Randevu oluşturmak için giriş yapmış olmanız gerekir.");

            if (user == null || !user.IsInRole("Member"))
                return new CreateAppointmentResult(false, "Yalnızca üyeler randevu oluşturabilir.");

            if (!DateTime.TryParseExact(
                    appointmentDate,
                    "yyyy-MM-ddTHH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate))
            {
                return new CreateAppointmentResult(
                    false, "Geçersiz tarih/saat. Örnek: 2026-12-20T10:30");
            }

            return await _appointmentService.CreateAppointmentAsync(
                userId, petId, serviceId, veterinarianId, parsedDate, ownerNotes);
        }

        [McpServerTool]
        [Description("Giriş yapmış üyenin evcil hayvanlarının yaklaşan aşılarını ve tarihlerini listeler. İsteğe bağlı olarak hayvan adı (petName) ve gün sayısı ile filtrelenebilir.")]
        public async Task<List<UpcomingVaccinationDto>> GetUpcomingVaccinations(
            [Description("Opsiyonel evcil hayvan adı (ör. Pamuk)")] string? petName = null,
            [Description("Kaç gün içindeki aşıların getirileceği (varsayılan 365)")] int days = 365)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user != null ? _userManager.GetUserId(user) : null;

            if (string.IsNullOrEmpty(userId) || user == null || !user.IsInRole("Member"))
                return new List<UpcomingVaccinationDto>();

            var list = await _queryService.GetUpcomingVaccinationsAsync(userId, Math.Clamp(days, 1, 365));

            if (!string.IsNullOrWhiteSpace(petName))
            {
                list = list
                    .Where(v => v.PetName?.Contains(
                        petName.Trim(), StringComparison.OrdinalIgnoreCase) == true)
                    .ToList();
            }

            return list;
        }

    }
}

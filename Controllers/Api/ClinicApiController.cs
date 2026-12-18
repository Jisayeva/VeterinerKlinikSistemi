using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api
{
    [ApiController]
    [Route("api/clinic")]
    public class ClinicApiController : ControllerBase
    {
        private readonly ClinicQueryService _queryService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClinicApiController(
            ClinicQueryService queryService,
            UserManager<ApplicationUser> userManager)
        {
            _queryService = queryService;
            _userManager = userManager;
        }

        // GET: /api/clinic/services?clinicId=1
        [HttpGet("services")]
        [AllowAnonymous]
        public async Task<IActionResult> GetServices([FromQuery] int? clinicId)
        {
            var services = await _queryService.GetActiveServicesAsync(clinicId);
            return Ok(services);
        }

        // GET: /api/clinic/veterinarians?clinicId=1
        [HttpGet("veterinarians")]
        [AllowAnonymous]
        public async Task<IActionResult> GetVeterinarians([FromQuery] int? clinicId)
        {
            var vets = await _queryService.GetActiveVeterinariansAsync(clinicId);
            return Ok(vets);
        }

        // GET: /api/clinic/vaccinations/upcoming?days=30
        [HttpGet("vaccinations/upcoming")]
        [Authorize(Roles = "Member")]
        public async Task<IActionResult> GetUpcomingVaccinations([FromQuery] int days = 30)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (days < 1 || days > 365)
                return BadRequest("Gün sayısı 1 ile 365 arasında olmalıdır.");

            var vaccinations = await _queryService.GetUpcomingVaccinationsAsync(userId, days);
            return Ok(vaccinations);
        }

        // GET: /api/clinic/appointments/my
        [HttpGet("appointments/my")]
        [Authorize(Roles = "Member")]
        public async Task<IActionResult> GetMyAppointments()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var appointments = await _queryService.GetAppointmentsForOwnerAsync(userId);
            return Ok(appointments);
        }
    }
}

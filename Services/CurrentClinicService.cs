using System.Security.Claims;

namespace VeterinerKlinikSistemi.Services
{
    public class CurrentClinicService : ICurrentClinicService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentClinicService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int? CurrentClinicId
        {
            get
            {
                var claimValue = _httpContextAccessor.HttpContext?.User?.FindFirstValue("ClinicId");
                if(int.TryParse(claimValue, out var clinicId))
                {
                    return clinicId;
                }
                return null;
            }
        }
    }
}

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

        // Giris yapan personelin oturumundaki (Claim) aktif klinik ID'sini okur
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

        // Kullanicinin tum sistemden sorumlu SuperAdmin rolunde olup olmadigini kontrol eder
        public bool IsSuperAdmin =>
            _httpContextAccessor.HttpContext?.User?.IsInRole("SuperAdmin") ?? false;
    }
}

using VeterinerKlinikSistemi.Models.Dtos;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class HomeDashboardViewModel
    {
        public List<ServiceDto> Services { get; set; } = new();
        public List<VeterinarianDto> Veterinarians { get; set; } = new();
    }
}

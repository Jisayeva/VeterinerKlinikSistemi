using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class ServiceViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        public int DurationMinutes { get; set; } = 30;

        [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

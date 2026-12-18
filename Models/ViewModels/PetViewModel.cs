using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class PetViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur (Kedi, Köpek vb.)")]
        [StringLength(40)]
        public string Species { get; set; } = string.Empty;

        [StringLength(60)]
        public string? Breed { get; set; }

        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public decimal? WeightKg { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class VaccinationViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        public int PetId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        public DateTime AdministeredDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        public DateTime? NextDueDate { get; set; }

        [StringLength(300)]
        public string? Notes { get; set; }
    }
}

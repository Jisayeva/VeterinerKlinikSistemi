using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class AppointmentCreateViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        public int PetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçimi zorunludur.")]
        public int VeterinarianId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçimi zorunludur.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        [DataType(DataType.DateTime)]
        public DateTime AppointmentDate { get; set; }

        [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
        public string? OwnerNotes { get; set; }
    }
}

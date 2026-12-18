using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class ExaminationRecordViewModel
    {
        public int Id { get; set; }
        public int AppointmentId { get; set; }

        [Required(ErrorMessage = "Tanı bilgisi zorunludur.")]
        [StringLength(500)]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Treatment { get; set; }

        [StringLength(1000)]
        public string? Prescription { get; set; }

        [DataType(DataType.Date)]
        public DateTime? FollowUpDate { get; set; }
    }
}

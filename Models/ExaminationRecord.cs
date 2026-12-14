using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class ExaminationRecord
    {
        public int Id { get; set; }

        [Required]
        public int ClinicId { get; set; }
        public Clinic Clinic { get; set; } = null!;

        [Required]
        public int AppointmentId {  get; set; }
        public Appointment Appointment { get; set; } = null!;

        [Required(ErrorMessage = "Tanı bilgisi zorunludur.")]
        [StringLength(500)]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Treatment {  get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Prescription {  get; set; }

        public DateTime? FollowUpDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

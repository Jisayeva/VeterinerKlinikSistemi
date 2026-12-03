using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models 
{
    public enum AppointmentStatus
    {
        Pending = 1,  //Bekleniyor
        Confirmed = 2, //Onaylandi
        Rejected = 3, //Reddedildi
        Completed = 4, //Tamamlandi
        Cancelled = 5 //Iptal edildi
    }

    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public int ClinicId {  get; set; }
        public Clinic Clinic { get; set; } = null!;

        [Required]
        public int PetId {  get; set; }
        public Pet Pet { get; set; } = null!;

        [Required]
        public int VeterinarianId { get; set; }
        public Veterinarian Veterinarian { get; set;} = null!;

        [Required]
        public int ServiceId { get; set; }
        public Service Service { get; set; } = null!;

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public DateTime EndDate {  get; set; }
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [StringLength(500)]
        public string? OwnerNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        //Muayene tanimlandiginda olusur
        public ExaminationRecord? ExaminationRecord { get; set; }
    }
}

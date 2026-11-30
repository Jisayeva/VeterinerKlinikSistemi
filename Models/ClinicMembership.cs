using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinikSistemi.Models
{
    public enum ClinicRole
    {
        ClinicAdmin = 1,
        Veterinarian = 2
    }
    public class ClinicMembership
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        [Required]
        public int ClinicId {  get; set; }
        public Clinic Clinic { get; set; } = null!;

        [Required]
        public ClinicRole Role { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public TimeSpan? WorkStartTime { get; set; }
        public TimeSpan? WorkEndTime { get; set; } 
    }
}

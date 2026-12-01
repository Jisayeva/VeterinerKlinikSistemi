using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace VeterinerKlinikSistemi.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required]
        public int ClinicId {  get; set; }
        public Clinic Clinic { get; set; } = null!;

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [Required]
        [Column(TypeName ="decimal(10,2)")]
        [Range(0, 100000, ErrorMessage = "Ücret 0'dan küçük olamaz.")]
        public decimal Price { get; set; }

        [Required]
        [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
        public int DurationMinutes { get; set; } = 30;
        public bool IsActive { get; set; } = true;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}

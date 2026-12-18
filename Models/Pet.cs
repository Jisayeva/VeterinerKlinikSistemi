using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace VeterinerKlinikSistemi.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required]
        public string OwnerUserId { get; set; } = string.Empty;
        public ApplicationUser Owner { get; set; } = null!;

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur (Kedi, Köpek vb.)")]
        [StringLength(40)]
        public string Species { get; set; } = string.Empty;

        [StringLength(60)]
        public string? Breed { get; set; }

        [Column(TypeName = "date")]
        public DateTime? BirthDate { get; set; }


        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public decimal? WeightKg {  get; set; }

        [StringLength(250)]
        public string? PhotoUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();


    }
}

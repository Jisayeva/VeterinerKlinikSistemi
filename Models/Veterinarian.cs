using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string Specialization { get; set; } = "Genel Veteriner Hekim";

        [StringLength(50)]
        public string? LicenseNumber { get; set; }


        [StringLength(1000)]
        public string? Biography { get; set; }
        public bool IsActive { get; set; } = true;

    }
}

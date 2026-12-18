using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class VeterinarianEditViewModel
    {
        public int Id { get; set; }
        public int MembershipId { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [StringLength(50)]
        public string? LicenseNumber { get; set; }

        [StringLength(1000)]
        public string? Biography { get; set; }

        [Required(ErrorMessage = "Mesai başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeSpan WorkStartTime { get; set; }

        [Required(ErrorMessage = "Mesai bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeSpan WorkEndTime { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class VeterinarianCreateViewModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string Specialization { get; set; } = "Genel Veteriner Hekim";

        [StringLength(50)]
        public string? LicenseNumber { get; set; }

        [StringLength(1000)]
        public string? Biography { get; set; }

        [Required(ErrorMessage = "Mesai başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Mesai bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(18, 0, 0);

        public bool IsActive { get; set; } = true;
    }
}

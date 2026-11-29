using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        public DateTime CreatedAt {  get; set; } = DateTime.UtcNow;

        // Iliskili Tablolar
        public ICollection<ClinicMembership> ClinicMemberships { get; set; } = new List<ClinicMembership>(); // Kullanicinin klinik uyelikleri
        public ICollection<Pet> Pets { get; set; } = new List<Pet>(); // Kullaniciya ait evcil hayvanlar 
    }
}

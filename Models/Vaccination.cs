using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class Vaccination
    {
        public int Id { get; set; }

        [Required]
        public int PetId {  get; set; }
        public Pet Pet { get; set; } = null!;

        //Aşının yapıldığı klinik bilgisi tutulur. 
        // Aşı başka bir klinikte yapılmışsa veya klinik bilinmiyorsa boş bırakılabilir.
        public int? ClinicId {  get; set; }
        public Clinic? Clinic { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
        public DateTime AdministeredDate {  get; set; }
        public DateTime? NextDueDate {  get; set; }

        [StringLength(300)]
        public string? Notes {  get; set; }
    }
}

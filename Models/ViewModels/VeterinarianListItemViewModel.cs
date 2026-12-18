namespace VeterinerKlinikSistemi.Models.ViewModels
{
    public class VeterinarianListItemViewModel
    {
        public int Id { get; set; }
        public int MembershipId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string? LicenseNumber { get; set; }
        public TimeSpan? WorkStartTime { get; set; }
        public TimeSpan? WorkEndTime { get; set; }
        public bool IsActive { get; set; }
    }
}

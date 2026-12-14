namespace VeterinerKlinikSistemi.Services
{
    // Aktif kullanicinin bagli oldugu klinik bilgisini ve super yonetici yetkisini saglar
    public interface ICurrentClinicService
    {
        int? CurrentClinicId { get; }
        bool IsSuperAdmin {  get; }
    }
}

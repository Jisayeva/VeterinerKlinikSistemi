namespace VeterinerKlinikSistemi.Models.Dtos
{
    public record ServiceDto(
        int Id,
        int ClinicId,
        string ClinicName,
        string Name,
        string? Description,
        int DurationMinutes,
        decimal Price);

    public record VeterinarianDto(
        int Id,
        int ClinicId,
        string ClinicName,
        string FullName,
        string Specialization,
        string? WorkStartTime,
        string? WorkEndTime);

    public record UpcomingVaccinationDto(
        int Id,
        int PetId,
        string PetName,
        string VaccineName,
        DateTime AdministeredDate,
        DateTime NextDueDate,
        string? ClinicName);

    public record AppointmentSummaryDto(
        int Id,
        string PetName,
        string VeterinarianName,
        string ServiceName,
        DateTime StartTr,
        DateTime EndTr,
        string Status);
}

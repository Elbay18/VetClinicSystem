namespace VetClinicSystem.Models;

public record PetSummaryDto(
    int Id,
    string Name,
    string Species,
    string Breed,
    double WeightKg,
    string OwnerEmail
);

public record AppointmentSlotDto(
    int Id,
    DateTime AppointmentDate,
    string PetName,
    string VeterinarianName,
    string ServiceName,
    string Status
);

public record DueVaccineDto(
    int PetId,
    string PetName,
    string OwnerEmail,
    string VaccineName,
    DateTime? NextDueDate
);

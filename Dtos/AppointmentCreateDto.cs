namespace VeterinerKlinikTakip.Dtos;

public record AppointmentCreateDto(
    int PetId,
    int VeterinarianId,
    int ServiceId,
    DateTime AppointmentDate
);
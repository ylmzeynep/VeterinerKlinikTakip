namespace VeterinerKlinikTakip.Dtos;

public record ServiceDto(
    int Id,
    string Name,
    int DurationMinutes,
    decimal Price
);
namespace POS_Backend.Logica.Dtos;

// Lo que el cliente envía para crear o actualizar una categoría.
public record CategoryRequest(
    string Name,
    string? Description);

// Lo que la API devuelve.
public record CategoryDto(
    int Id,
    string Name,
    string? Description,
    bool IsActive);

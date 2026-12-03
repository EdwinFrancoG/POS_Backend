using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default);
    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<string> CreateAsync(CategoryRequest request, CancellationToken ct = default);
    Task<string> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default);
    Task<string> ActivateAsync(int id, CancellationToken ct = default);
    Task<string> DeactivateAsync(int id, CancellationToken ct = default);
}

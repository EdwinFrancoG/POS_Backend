using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface IProductService
{
    Task<List<ProductDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<ProductDto>> SearchAsync(string? text, CancellationToken ct = default);
    Task<List<ProductDto>> GetLowStockAsync(CancellationToken ct = default);
    Task<string> CreateAsync(ProductRequest request, CancellationToken ct = default);
    Task<string> UpdateAsync(int id, ProductRequest request, CancellationToken ct = default);
    Task<string> ActivateAsync(int id, CancellationToken ct = default);
    Task<string> DeactivateAsync(int id, CancellationToken ct = default);
}
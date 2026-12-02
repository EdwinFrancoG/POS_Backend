using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface ISupplierService
{
    Task<List<SupplierDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default);
    Task<SupplierDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<string> CreateAsync(SupplierRequest request, CancellationToken ct = default);
    Task<string> UpdateAsync(int id, SupplierRequest request, CancellationToken ct = default);
    Task<string> ActivateAsync(int id, CancellationToken ct = default);
    Task<string> DeactivateAsync(int id, CancellationToken ct = default);
}
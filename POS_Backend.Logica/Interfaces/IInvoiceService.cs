using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface IInvoiceService
{
    Task<List<InvoiceDto>> GetAllAsync(
        DateTime? fromDate, DateTime? toDate, int? customerId, string? status, CancellationToken ct = default);
    Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<string> CreateAsync(InvoiceRequest request, CancellationToken ct = default);
    Task<string> VoidAsync(int id, VoidInvoiceRequest request, CancellationToken ct = default);
}

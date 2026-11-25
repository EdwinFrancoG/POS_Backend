using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface IJournalEntryService
{
    Task<List<JournalEntryDto>> GetAllAsync(DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);
    Task<JournalEntryDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<string> CreateAsync(JournalEntryRequest request, CancellationToken ct = default);
    Task<string> VoidAsync(int id, VoidJournalEntryRequest request, CancellationToken ct = default);
}
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POS_Backend.Datos;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

public class JournalEntryService : IJournalEntryService
{
    private const string NumberPrefix = "AS-";
    private const string TemporaryNumberPrefix = "TMP-";

    private readonly AppDbContext _db;
    private readonly JournalEntryDomain _journalEntryDomain;
    private readonly ILogger<JournalEntryService> _logger;

    public JournalEntryService(
        AppDbContext db, JournalEntryDomain journalEntryDomain, ILogger<JournalEntryService> logger)
    {
        _db = db;
        _journalEntryDomain = journalEntryDomain;
        _logger = logger;
    }

    public async Task<List<JournalEntryDto>> GetAllAsync(
        DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
    {
        var fromInclusive = fromDate?.Date;
        var toExclusive = toDate?.Date.AddDays(1);

        var query = EntriesWithAccounts().AsNoTracking();

        if (fromInclusive is not null)
            query = query.Where(e => e.Date >= fromInclusive.Value);

        if (toExclusive is not null)
            query = query.Where(e => e.Date < toExclusive.Value);

        var entries = await query
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .ToListAsync(ct);

        return entries.Select(ToDto).ToList();
    }

    public async Task<JournalEntryDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entry = await EntriesWithAccounts().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        return entry is null ? null : ToDto(entry);
    }

    public async Task<string> CreateAsync(JournalEntryRequest request, CancellationToken ct = default)
    {
        try
        {
            var accounts = await GetLedgerAccountsAsync(request, ct);

            var response = _journalEntryDomain.VerifyCreation(request, accounts);
            if (!ServiceResponse.IsOk(response)) return response;

            var entry = _journalEntryDomain.BuildEntry(request);
            await SaveEntryAsync(entry, ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al crear el asiento.");
            return ex.Message;
        }
    }

    public async Task<string> VoidAsync(int id, VoidJournalEntryRequest request, CancellationToken ct = default)
    {
        try
        {
            var original = await _db.JournalEntries
                .Include(e => e.JournalEntryLines)
                .FirstOrDefaultAsync(e => e.Id == id, ct);

            if (original is null) return $"No existe el asiento con id {id}.";

            var response = _journalEntryDomain.VerifyVoid(original, request);
            if (!ServiceResponse.IsOk(response)) return response;

            return await SaveReversalAsync(original, request, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al anular el asiento {JournalEntryId}.", id);
            return ex.Message;
        }
    }

    private async Task<Dictionary<int, LedgerAccount>> GetLedgerAccountsAsync(
        JournalEntryRequest request, CancellationToken ct)
    {
        var accountIds = (request.Lines ?? new List<JournalEntryLineRequest>())
            .Select(l => l.LedgerAccountId)
            .Distinct()
            .ToList();

        return await _db.LedgerAccounts
            .AsNoTracking()
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);
    }

    private async Task SaveEntryAsync(JournalEntry entry, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        await AddWithNumberAsync(entry, ct);

        await transaction.CommitAsync(ct);
    }

    private async Task<string> SaveReversalAsync(
        JournalEntry original, VoidJournalEntryRequest request, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        if (await _db.JournalEntries.AnyAsync(e => e.ReversedEntryId == original.Id, ct))
            return "Este asiento ya tiene una reversa registrada.";

        var reversal = _journalEntryDomain.BuildReversal(original, request);
        _journalEntryDomain.MarkAsVoided(original);

        await AddWithNumberAsync(reversal, ct);

        await transaction.CommitAsync(ct);

        return ServiceResponse.Ok;
    }

    private async Task AddWithNumberAsync(JournalEntry entry, CancellationToken ct)
    {
        entry.Number = TemporaryNumberPrefix + Guid.NewGuid().ToString("N")[..12];
        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync(ct);

        entry.Number = $"{NumberPrefix}{entry.Id:D6}";
        await _db.SaveChangesAsync(ct);
    }

    private IQueryable<JournalEntry> EntriesWithAccounts() =>
        _db.JournalEntries
            .Include(e => e.JournalEntryLines)
            .ThenInclude(l => l.LedgerAccount);

    private static JournalEntryDto ToDto(JournalEntry entry) => new(
        entry.Id, entry.Number, entry.Date, entry.Description, entry.Source, entry.Status,
        entry.TotalDebit, entry.TotalCredit, entry.UserId, entry.ReversedEntryId,
        entry.JournalEntryLines
            .OrderBy(l => l.Id)
            .Select(l => new JournalEntryLineDto(
                l.LedgerAccountId, l.LedgerAccount.Code, l.LedgerAccount.Name,
                l.Debit, l.Credit, l.Description))
            .ToList());
}
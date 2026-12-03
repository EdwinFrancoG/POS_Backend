using POS_Backend.Datos.Models;
using POS_Backend.Logica.Constants;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Logica.Domain;

public class JournalEntryDomain
{
    private const int MinimumLines = 2;
    private const int MoneyDecimals = 2;

    public string VerifyCreation(JournalEntryRequest request, IReadOnlyDictionary<int, LedgerAccount> accounts)
    {
        var errors = GetRequestErrors(request);

        if (errors.Count == 0)
            errors = GetAccountErrors(request, accounts);

        return ServiceResponse.FromErrors(errors);
    }

    public string VerifyVoid(JournalEntry original, VoidJournalEntryRequest request)
    {
        if (request.UserId <= 0)
            return "El usuario es obligatorio.";

        if (original.Status == JournalEntryStatus.Voided)
            return "El asiento ya está anulado.";

        if (original.Source == JournalEntrySource.Reversal || original.ReversedEntryId is not null)
            return "No se puede anular un asiento de reversa.";

        if (IsGeneratedByAnotherModule(original))
            return "Este asiento lo generó otro módulo (venta, compra, pago o inventario) y debe anularse desde ese módulo.";

        return ServiceResponse.Ok;
    }

    public JournalEntry BuildEntry(JournalEntryRequest request)
    {
        var lines = GetLines(request);

        return new JournalEntry
        {
            Date = request.Date.Date,
            Description = TextHelper.CleanText(request.Description),
            Source = JournalEntrySource.Manual,
            Status = JournalEntryStatus.Posted,
            TotalDebit = lines.Sum(l => l.Debit),
            TotalCredit = lines.Sum(l => l.Credit),
            UserId = request.UserId,
            JournalEntryLines = lines.Select(l => new JournalEntryLine
            {
                LedgerAccountId = l.LedgerAccountId,
                Debit = l.Debit,
                Credit = l.Credit,
                Description = TextHelper.CleanText(l.Description)
            }).ToList()
        };
    }

    public JournalEntry BuildReversal(JournalEntry original, VoidJournalEntryRequest request) => new()
    {
        Date = DateTime.Today,
        Description = TextHelper.CleanText(request.Description) ?? $"Anulación del asiento {original.Number}",
        Source = JournalEntrySource.Reversal,
        Status = JournalEntryStatus.Posted,
        ReversedEntryId = original.Id,
        TotalDebit = original.TotalCredit,
        TotalCredit = original.TotalDebit,
        UserId = request.UserId,
        JournalEntryLines = original.JournalEntryLines.Select(l => new JournalEntryLine
        {
            LedgerAccountId = l.LedgerAccountId,
            Debit = l.Credit,
            Credit = l.Debit,
            Description = l.Description
        }).ToList()
    };

    public void MarkAsVoided(JournalEntry entry) => entry.Status = JournalEntryStatus.Voided;

    private static List<string> GetRequestErrors(JournalEntryRequest request)
    {
        var errors = new List<string>();
        var lines = GetLines(request);

        if (request.UserId <= 0)
            errors.Add("El usuario es obligatorio.");

        if (request.Date.Date > DateTime.Today)
            errors.Add("La fecha del asiento no puede ser futura.");

        if (lines.Count < MinimumLines)
            errors.Add($"El asiento necesita al menos {MinimumLines} líneas.");

        for (var i = 0; i < lines.Count; i++)
            AddLineErrors(lines[i], lineNumber: i + 1, errors);

        if (errors.Count == 0)
            AddBalanceError(lines, errors);

        return errors;
    }

    private static void AddLineErrors(JournalEntryLineRequest line, int lineNumber, List<string> errors)
    {
        if (line.Debit < 0 || line.Credit < 0)
            errors.Add($"Línea {lineNumber}: los montos no pueden ser negativos.");
        else if ((line.Debit > 0) == (line.Credit > 0))
            errors.Add($"Línea {lineNumber}: debe tener un débito o un crédito, no ambos ni ninguno.");

        if (decimal.Round(line.Debit, MoneyDecimals) != line.Debit ||
            decimal.Round(line.Credit, MoneyDecimals) != line.Credit)
            errors.Add($"Línea {lineNumber}: los montos admiten máximo {MoneyDecimals} decimales.");
    }

    private static void AddBalanceError(List<JournalEntryLineRequest> lines, List<string> errors)
    {
        var totalDebit = lines.Sum(l => l.Debit);
        var totalCredit = lines.Sum(l => l.Credit);

        if (totalDebit != totalCredit)
            errors.Add($"El asiento no cuadra: débitos {totalDebit:N2} y créditos {totalCredit:N2}.");
    }

    private static List<string> GetAccountErrors(
        JournalEntryRequest request, IReadOnlyDictionary<int, LedgerAccount> accounts)
    {
        var errors = new List<string>();
        var accountIds = GetLines(request).Select(l => l.LedgerAccountId).Distinct();

        foreach (var id in accountIds)
        {
            if (!accounts.TryGetValue(id, out var account))
                errors.Add($"La cuenta con id {id} no existe.");
            else if (!account.IsActive)
                errors.Add($"La cuenta {account.Code} - {account.Name} está inactiva.");
            else if (!account.AllowsPosting)
                errors.Add($"La cuenta {account.Code} - {account.Name} no acepta movimientos (es una cuenta de agrupación).");
        }

        return errors;
    }

    private static bool IsGeneratedByAnotherModule(JournalEntry entry) =>
        entry.InvoiceId is not null ||
        entry.PurchaseOrderId is not null ||
        entry.PaymentId is not null ||
        entry.InventoryMovementId is not null ||
        entry.SupplierPaymentId is not null;

    private static List<JournalEntryLineRequest> GetLines(JournalEntryRequest request) =>
        request.Lines ?? new List<JournalEntryLineRequest>();
}
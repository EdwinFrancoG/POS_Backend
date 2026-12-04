using System.Globalization;
using Microsoft.EntityFrameworkCore;
using POS_Backend.Datos;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Constants;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

// Controller -> InvoiceService -> InvoiceDomain.
// El Service consulta la base de datos, le pasa los datos al Domain para que valide
// y calcule, y guarda todo en una sola transacción.
// Los errores inesperados los atiende GlobalExceptionHandler.
public class InvoiceService : IInvoiceService
{
    private readonly AppDbContext _db;
    private readonly InvoiceDomain _invoiceDomain;
    private readonly InventoryMovementDomain _inventoryMovementDomain;

    public InvoiceService(
        AppDbContext db, InvoiceDomain invoiceDomain, InventoryMovementDomain inventoryMovementDomain)
    {
        _db = db;
        _invoiceDomain = invoiceDomain;
        _inventoryMovementDomain = inventoryMovementDomain;
    }

    // ===== Consultas =====

    public async Task<List<InvoiceDto>> GetAllAsync(
        DateTime? fromDate, DateTime? toDate, int? customerId, string? status, CancellationToken ct = default)
    {
        var query = InvoicesWithDetails().AsNoTracking();

        if (fromDate is not null)
            query = query.Where(i => i.Date >= fromDate.Value.Date);

        if (toDate is not null)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(i => i.Date < toExclusive);
        }

        if (customerId is not null)
            query = query.Where(i => i.CustomerId == customerId);

        if (Enum.TryParse<InvoiceStatus>(status, ignoreCase: true, out var parsedStatus))
            query = query.Where(i => i.Status == parsedStatus);

        var invoices = await query
            .OrderByDescending(i => i.Date)
            .ThenByDescending(i => i.Id)
            .ToListAsync(ct);

        return invoices.Select(ToDto).ToList();
    }

    public async Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var invoice = await InvoicesWithDetails().AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        return invoice is null ? null : ToDto(invoice);
    }


    public async Task<string> CreateAsync(InvoiceRequest request, CancellationToken ct = default)
    {
        var data = _invoiceDomain.Normalize(request);
        var now = DateTime.Now;

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var facts = await GetCreationFactsAsync(data, now, ct);

        var response = _invoiceDomain.VerifyCreation(data, facts);
        if (!ServiceResponse.IsOk(response)) return response;

        var invoice = _invoiceDomain.BuildInvoice(data, facts, now);
        _invoiceDomain.AssignNumber(invoice, facts.NumberRange!);

        _db.Invoices.Add(invoice);

        try
        {
            await _db.SaveChangesAsync(ct);

            foreach (var line in invoice.InvoiceLines)
            {
                var product = facts.Products[line.ProductId];
                product.Stock -= line.Quantity;
                AddInventoryMovement(product, line.Quantity, InventoryMovementType.Exit,
                    invoice, $"Venta factura {invoice.InvoiceNumber}");
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return "Otra factura tomó el mismo número al mismo tiempo. Intenta de nuevo.";
        }

        return ServiceResponse.Ok;
    }


    public async Task<string> VoidAsync(int id, VoidInvoiceRequest request, CancellationToken ct = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var invoice = await _db.Invoices
            .Include(i => i.InvoiceLines)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

        if (invoice is null) return $"No existe la factura con id {id}.";

        var hasPayments = await _db.Payments.AnyAsync(p => p.InvoiceId == id, ct);

        var response = _invoiceDomain.VerifyVoid(invoice, request, hasPayments);
        if (!ServiceResponse.IsOk(response)) return response;

        _invoiceDomain.MarkAsVoided(invoice, request);

        var productIds = invoice.InvoiceLines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        foreach (var line in invoice.InvoiceLines)
        {
            if (!products.TryGetValue(line.ProductId, out var product)) continue;

            product.Stock += line.Quantity;
            AddInventoryMovement(product, line.Quantity, InventoryMovementType.Entry,
                invoice, $"Anulación factura {invoice.InvoiceNumber}", request.UserId);
        }

        try
        {
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return "La factura fue modificada por otro usuario. Vuelve a consultarla e intenta de nuevo.";
        }

        return ServiceResponse.Ok;
    }


    private async Task<InvoiceCreationFacts> GetCreationFactsAsync(
        InvoiceRequest data, DateTime now, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == data.CustomerId, ct);

        var userIsActive = await _db.Users.AnyAsync(u => u.Id == data.UserId && u.IsActive, ct);

        var productIds = data.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var activeRanges = await _db.InvoiceNumberRanges
            .Where(r => r.IsActive)
            .OrderBy(r => r.Id)
            .ToListAsync(ct);
        var range = activeRanges.FirstOrDefault(r => _invoiceDomain.IsRangeUsable(r, now));

        var pendingBalance = await _db.Invoices
            .Where(i => i.CustomerId == data.CustomerId && i.Status == InvoiceStatus.Emitida)
            .SumAsync(i => (decimal?)i.Balance, ct) ?? 0;

        return new InvoiceCreationFacts(customer, userIsActive, products, range, pendingBalance);
    }

    private void AddInventoryMovement(
        Product product, decimal quantity, string type, Invoices invoice, string notes, int? userId = null)
    {
        var movement = _inventoryMovementDomain.CreateMovement(product.Id, quantity, type, notes);
        movement.InvoiceId = invoice.Id;
        movement.UnitCost = product.AverageCost;
        movement.ResultingStock = product.Stock.ToString(CultureInfo.InvariantCulture);
        movement.UserId = userId ?? invoice.UserId;

        _db.InventoryMovements.Add(movement);
    }

    private IQueryable<Invoices> InvoicesWithDetails() =>
        _db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.InvoiceNumberRange)
            .Include(i => i.InvoiceLines);

    private static InvoiceDto ToDto(Invoices invoice) => new(
        invoice.Id,
        invoice.InvoiceNumber,
        invoice.InvoiceNumberRange?.Cai,
        invoice.Date,
        invoice.DueDate,
        invoice.PaymentTerm.ToString(),
        invoice.Status.ToString(),
        invoice.CustomerId,
        invoice.Customer?.Name ?? string.Empty,
        invoice.UserId,
        invoice.Subtotal,
        invoice.Discount,
        invoice.ExemptAmount,
        invoice.TaxableAmount,
        invoice.Tax,
        invoice.Total,
        invoice.Balance,
        invoice.Notes,
        invoice.VoidReason,
        invoice.InvoiceLines
            .OrderBy(l => l.Id)
            .Select(l => new InvoiceLineDto(
                l.Id, l.ProductId, l.Description, l.Quantity, l.UnitPrice,
                l.Discount, l.TaxRate, l.Tax, l.Total))
            .ToList());
}

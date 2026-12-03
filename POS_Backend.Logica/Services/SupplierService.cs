using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POS_Backend.Datos;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

public class SupplierService : ISupplierService
{
    private readonly AppDbContext _db;
    private readonly SupplierDomain _supplierDomain;
    private readonly ILogger<SupplierService> _logger;

    public SupplierService(AppDbContext db, SupplierDomain supplierDomain, ILogger<SupplierService> logger)
    {
        _db = db;
        _supplierDomain = supplierDomain;
        _logger = logger;
    }

    public async Task<List<SupplierDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default)
    {
        var query = _db.Suppliers.AsNoTracking();

        if (onlyActive)
            query = query.Where(s => s.IsActive);

        var suppliers = await query.OrderBy(s => s.Name).ToListAsync(ct);
        return suppliers.Select(ToDto).ToList();
    }

    public async Task<SupplierDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var supplier = await _db.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        return supplier is null ? null : ToDto(supplier);
    }

    public async Task<string> CreateAsync(SupplierRequest request, CancellationToken ct = default)
    {
        try
        {
            var data = _supplierDomain.Normalize(request);

            var response = await VerifyDataAsync(data, null, ct);
            if (!ServiceResponse.IsOk(response)) return response;

            _db.Suppliers.Add(ToEntity(data));
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al crear el proveedor.");
            return ex.Message;
        }
    }

    public async Task<string> UpdateAsync(int id, SupplierRequest request, CancellationToken ct = default)
    {
        try
        {
            var supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (supplier is null) return NotFoundMessage(id);

            var data = _supplierDomain.Normalize(request);

            var response = await VerifyDataAsync(data, id, ct);
            if (!ServiceResponse.IsOk(response)) return response;

            ApplyChanges(supplier, data);
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al actualizar el proveedor {SupplierId}.", id);
            return ex.Message;
        }
    }

    public Task<string> ActivateAsync(int id, CancellationToken ct = default) =>
        ChangeStatusAsync(id, isActive: true, ct);

    public Task<string> DeactivateAsync(int id, CancellationToken ct = default) =>
        ChangeStatusAsync(id, isActive: false, ct);

    private async Task<string> ChangeStatusAsync(int id, bool isActive, CancellationToken ct)
    {
        try
        {
            var supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (supplier is null) return NotFoundMessage(id);

            supplier.IsActive = isActive;
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cambiar el estado del proveedor {SupplierId}.", id);
            return ex.Message;
        }
    }

    private async Task<string> VerifyDataAsync(SupplierRequest data, int? currentId, CancellationToken ct)
    {
        var codeExists = await _db.Suppliers.AnyAsync(
            s => s.Code == data.Code && (currentId == null || s.Id != currentId), ct);

        var rtnExists = data.Rtn is not null && await _db.Suppliers.AnyAsync(
            s => s.Rtn == data.Rtn && (currentId == null || s.Id != currentId), ct);

        return _supplierDomain.VerifyData(data, codeExists, rtnExists);
    }

    private static string NotFoundMessage(int id) => $"No existe el proveedor con id {id}.";

    private static Supplier ToEntity(SupplierRequest data)
    {
        var supplier = new Supplier { IsActive = true };
        ApplyChanges(supplier, data);
        return supplier;
    }

    private static void ApplyChanges(Supplier supplier, SupplierRequest data)
    {
        supplier.Code = data.Code;
        supplier.Name = data.Name;
        supplier.Rtn = data.Rtn;
        supplier.ContactName = data.ContactName;
        supplier.Phone = data.Phone;
        supplier.Email = data.Email;
        supplier.Address = data.Address;
        supplier.CreditDays = data.CreditDays;
    }

    private static SupplierDto ToDto(Supplier s) =>
        new(s.Id, s.Code, s.Name, s.Rtn, s.ContactName, s.Phone, s.Email, s.Address, s.CreditDays, s.IsActive);
}
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POS_Backend.Datos;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

public class ProductService : IProductService
{
    private readonly AppDbContext _db;
    private readonly ProductDomain _productDomain;
    private readonly ILogger<ProductService> _logger;

    public ProductService(AppDbContext db, ProductDomain productDomain, ILogger<ProductService> logger)
    {
        _db = db;
        _productDomain = productDomain;
        _logger = logger;
    }

    public async Task<List<ProductDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).AsQueryable();

        if (onlyActive)
            query = query.Where(p => p.IsActive);

        var products = await query.OrderBy(p => p.Name).ToListAsync(ct);
        return products.Select(ToDto).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        return product is null ? null : ToDto(product);
    }

    public async Task<List<ProductDto>> SearchAsync(string? text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<ProductDto>();

        var searchText = text.Trim();
        var lowered = searchText.ToLower();

        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive &&
                (p.Name.ToLower().Contains(lowered) ||
                 p.Code.ToLower().Contains(lowered) ||
                 (p.Barcode != null && p.Barcode == searchText)))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        return products.Select(ToDto).ToList();
    }

    public async Task<List<ProductDto>> GetLowStockAsync(CancellationToken ct = default)
    {
        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Stock <= p.MinimumStock)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        return products.Select(ToDto).ToList();
    }

    public async Task<string> CreateAsync(ProductRequest request, CancellationToken ct = default)
    {
        try
        {
            var data = _productDomain.Normalize(request);

            var response = await VerifyDataAsync(data, null, ct);
            if (!ServiceResponse.IsOk(response)) return response;

            _db.Products.Add(ToEntity(data));
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al crear el producto.");
            return ex.Message;
        }
    }

    public async Task<string> UpdateAsync(int id, ProductRequest request, CancellationToken ct = default)
    {
        try
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFoundMessage(id);

            var data = _productDomain.Normalize(request);

            var response = await VerifyDataAsync(data, id, ct);
            if (!ServiceResponse.IsOk(response)) return response;

            ApplyChanges(product, data);
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al actualizar el producto {ProductId}.", id);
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
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return NotFoundMessage(id);

            product.IsActive = isActive;
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cambiar el estado del producto {ProductId}.", id);
            return ex.Message;
        }
    }

    private async Task<string> VerifyDataAsync(ProductRequest data, int? currentId, CancellationToken ct)
    {
        var facts = new ProductReferenceFacts(
            CodeExists: await _db.Products.AnyAsync(
                p => p.Code == data.Code && (currentId == null || p.Id != currentId), ct),
            BarcodeExists: data.Barcode is not null && await _db.Products.AnyAsync(
                p => p.Barcode == data.Barcode && (currentId == null || p.Id != currentId), ct),
            CategoryExists: await _db.Categories.AnyAsync(c => c.Id == data.CategoryId, ct),
            SupplierExists: data.SupplierId is null ||
                await _db.Suppliers.AnyAsync(s => s.Id == data.SupplierId, ct));

        return _productDomain.VerifyData(data, facts);
    }

    private static string NotFoundMessage(int id) => $"No existe el producto con id {id}.";

    private static Product ToEntity(ProductRequest data)
    {
        var product = new Product { IsActive = true, Stock = data.Stock };
        ApplyChanges(product, data);
        return product;
    }

    private static void ApplyChanges(Product product, ProductRequest data)
    {
        product.Code = data.Code;
        product.Barcode = data.Barcode;
        product.Name = data.Name;
        product.Description = data.Description;
        product.UnitOfMeasure = data.UnitOfMeasure;
        product.CategoryId = data.CategoryId;
        product.SupplierId = data.SupplierId;
        product.AverageCost = data.AverageCost;
        product.SalePrice = data.SalePrice;
        product.TaxRate = data.TaxRate;
        product.MinimumStock = data.MinimumStock;
    }

    private static ProductDto ToDto(Product p) => new(
        p.Id, p.Code, p.Barcode, p.Name, p.Description, p.UnitOfMeasure,
        p.CategoryId, p.Category?.Name ?? string.Empty, p.SupplierId,
        p.AverageCost, p.SalePrice, p.TaxRate, p.Stock, p.MinimumStock, p.IsActive);
}
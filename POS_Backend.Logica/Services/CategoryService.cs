using Microsoft.EntityFrameworkCore;
using POS_Backend.Datos;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

// Controller -> CategoryService -> CategoryDomain.
// El Domain valida (reglas de negocio) y devuelve "OK" o el mensaje de error;
// el Service consulta y guarda en la base de datos.
// Los errores inesperados los atiende GlobalExceptionHandler.
public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;
    private readonly CategoryDomain _categoryDomain;

    public CategoryService(AppDbContext db, CategoryDomain categoryDomain)
    {
        _db = db;
        _categoryDomain = categoryDomain;
    }

    public async Task<List<CategoryDto>> GetAllAsync(bool onlyActive, CancellationToken ct = default)
    {
        var query = _db.Categories.AsNoTracking().AsQueryable();

        if (onlyActive)
            query = query.Where(c => c.IsActive);

        var categories = await query.OrderBy(c => c.Name).ToListAsync(ct);
        return categories.Select(ToDto).ToList();
    }

    public async Task<CategoryDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var category = await _db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        return category is null ? null : ToDto(category);
    }

    public async Task<string> CreateAsync(CategoryRequest request, CancellationToken ct = default)
    {
        var category = new Category
        {
            Name = request.Name,
            Description = request.Description,
            IsActive = true
        };

        // Valida el nombre, lo recorta y revisa que no esté repetido.
        var response = await _categoryDomain.VerificarCreacion(category);
        if (!ServiceResponse.IsOk(response)) return response;

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return ServiceResponse.Ok;
    }

    public async Task<string> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default)
    {
        var data = new Category
        {
            Id = id,
            Name = request.Name,
            Description = request.Description
        };

        // Valida el nombre, revisa que la categoría exista y que el nombre no lo use otra.
        var response = await _categoryDomain.VerificarActualizacion(data);
        if (!ServiceResponse.IsOk(response)) return response;

        var category = await _db.Categories.FirstAsync(c => c.Id == id, ct);
        category.Name = data.Name;
        category.Description = data.Description;
        await _db.SaveChangesAsync(ct);

        return ServiceResponse.Ok;
    }

    public Task<string> ActivateAsync(int id, CancellationToken ct = default) =>
        ChangeStatusAsync(id, isActive: true, ct);

    public Task<string> DeactivateAsync(int id, CancellationToken ct = default) =>
        ChangeStatusAsync(id, isActive: false, ct);

    private async Task<string> ChangeStatusAsync(int id, bool isActive, CancellationToken ct)
    {
        // Revisa que exista y que no tenga productos activos si se va a desactivar.
        var response = await _categoryDomain.VerificarCambioEstado(id, isActive);
        if (!ServiceResponse.IsOk(response)) return response;

        var category = await _db.Categories.FirstAsync(c => c.Id == id, ct);
        category.IsActive = isActive;
        await _db.SaveChangesAsync(ct);

        return ServiceResponse.Ok;
    }

    private static CategoryDto ToDto(Category category) =>
        new(category.Id, category.Name, category.Description, category.IsActive);
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public class Category
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; }
        = new List<Product>();

    // ===== Reglas de negocio =====

    // Solo una categoria activa puede asignarse a productos nuevos
    public bool CanBeUsed() => IsActive;

    // Validaciones antes de guardar (las llama el service)
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("El nombre de la categoria es obligatorio.");
        if (Name.Length > 100)
            throw new InvalidOperationException("El nombre de la categoria no puede superar 100 caracteres.");
    }

    // Desactivar: no se permite si tiene productos activos.
    // El service consulta la base de datos y pasa el resultado.
    public void Deactivate(bool hasActiveProducts)
    {
        if (!IsActive)
            throw new InvalidOperationException("La categoria ya esta inactiva.");
        if (hasActiveProducts)
            throw new InvalidOperationException("No se puede desactivar una categoria con productos activos.");
        IsActive = false;
    }

    public void Activate()
    {
        if (IsActive)
            throw new InvalidOperationException("La categoria ya esta activa.");
        IsActive = true;
    }
}

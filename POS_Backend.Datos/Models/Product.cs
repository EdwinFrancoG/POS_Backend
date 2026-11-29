using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Product
{
    [Key]
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string UnitOfMeasure { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public int? SupplierId { get; set; }

    [Column(TypeName = "decimal(18,2)")] public decimal AverageCost { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal SalePrice { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal TaxRate { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Stock { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal MinimumStock { get; set; }

    public bool IsActive { get; set; }

    [ForeignKey("CategoryId")]
    public Category Category { get; set; } = null!;

    public ICollection<InventoryMovement> InventoryMovements { get; set; }
        = new List<InventoryMovement>();

    // ===== Reglas de negocio =====

    // El stock nunca puede quedar negativo.
    // Cantidad positiva = entrada, negativa = salida.
    public void AdjustStock(decimal quantity)
    {
        if (!IsActive)
            throw new InvalidOperationException("No se puede mover el stock de un producto inactivo.");
        if (Stock + quantity < 0)
            throw new InvalidOperationException("El stock no puede ser negativo.");
        Stock += quantity;
    }

    // Indica si hay que reponer el producto.
    public bool IsBelowMinimumStock() => Stock <= MinimumStock;

    // Validaciones antes de guardar (las llama el service).
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Code))
            throw new InvalidOperationException("El codigo del producto es obligatorio.");
        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("El nombre del producto es obligatorio.");
        if (SalePrice < 0)
            throw new InvalidOperationException("El precio de venta no puede ser negativo.");
        if (AverageCost < 0)
            throw new InvalidOperationException("El costo promedio no puede ser negativo.");
        if (TaxRate < 0)
            throw new InvalidOperationException("La tasa de impuesto no puede ser negativa.");
        if (MinimumStock < 0)
            throw new InvalidOperationException("El stock minimo no puede ser negativo.");
    }
}
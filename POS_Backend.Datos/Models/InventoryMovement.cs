using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class InventoryMovement
{
    // Tipos de movimiento
    public const string TypeIn = "Entrada";
    public const string TypeOut = "Salida";
    public const string TypeAdjustment = "Ajuste";

    [Key]
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string Type { get; set; } = string.Empty;
    public DateTime Date { get; set; }

    [Column(TypeName = "decimal(18,2)")] public decimal Quantity { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal UnitCost { get; set; }

    public string? ResultingStock { get; set; }

    public int? InvoiceId { get; set; }
    public int? PurchaseOrderId { get; set; }

    public string? Notes { get; set; }

    public int UserId { get; set; }

    [ForeignKey("ProductId")]
    public Product Product { get; set; } = null!;

    // ===== Reglas de negocio =====

    // Cantidad con signo para aplicar al stock:
    // Salida resta; Entrada suma; Ajuste usa la cantidad tal cual (puede ser negativa).
    public decimal SignedQuantity() => Type == TypeOut ? -Quantity : Quantity;

    // Validaciones antes de guardar (las llama el service)
    public void Validate()
    {
        if (ProductId <= 0)
            throw new InvalidOperationException("Debe indicar un producto.");
        if (UserId <= 0)
            throw new InvalidOperationException("Debe indicar el usuario.");
        if (Type != TypeIn && Type != TypeOut && Type != TypeAdjustment)
            throw new InvalidOperationException("El tipo de movimiento no es valido.");

        if (Type == TypeAdjustment)
        {
            if (Quantity == 0)
                throw new InvalidOperationException("El ajuste no puede ser cero.");
        }
        else if (Quantity <= 0)
        {
            throw new InvalidOperationException("La cantidad debe ser mayor a cero.");
        }

        if (UnitCost < 0)
            throw new InvalidOperationException("El costo unitario no puede ser negativo.");
        if (InvoiceId.HasValue && PurchaseOrderId.HasValue)
            throw new InvalidOperationException("Un movimiento no puede provenir de una factura y una orden de compra a la vez.");
        if (Type == TypeAdjustment && string.IsNullOrWhiteSpace(Notes))
            throw new InvalidOperationException("Un ajuste de inventario requiere una nota que lo justifique.");
    }

    // Aplica el movimiento al stock del producto (el service carga el producto y lo pasa).
    // Product.AdjustStock ya impide que el stock quede negativo.
    public void ApplyTo(Product product)
    {
        if (product.Id != ProductId)
            throw new InvalidOperationException("El producto no corresponde al movimiento.");
        Validate();
        product.AdjustStock(SignedQuantity());
    }
}
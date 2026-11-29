using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS_Backend.Datos.Models
{
    public class PurchaseOrderLine
    {
        [Key]
        public int Id { get; set; }

        public int PurchaseOrderId { get; set; }
        public int ProductId { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal ReceivedQuantity { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal UnitCost { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TaxRate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Subtotal { get; set; }

        [ForeignKey("PurchaseOrderId")]
        public PurchaseOrder PurchaseOrder { get; set; } = null!;

        // Cantidad que falta por recibir (calculada, no se guarda en la base de datos)
        [NotMapped]
        public decimal PendingQuantity => Quantity - ReceivedQuantity;

        // ===== Reglas de negocio =====

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (ProductId <= 0)
                throw new InvalidOperationException("Debe indicar un producto.");
            if (Quantity <= 0)
                throw new InvalidOperationException("La cantidad debe ser mayor a cero.");
            if (UnitCost < 0)
                throw new InvalidOperationException("El costo unitario no puede ser negativo.");
            if (TaxRate < 0)
                throw new InvalidOperationException("La tasa de impuesto no puede ser negativa.");
            if (ReceivedQuantity < 0 || ReceivedQuantity > Quantity)
                throw new InvalidOperationException("La cantidad recibida no puede ser negativa ni superar la pedida.");
        }

        // Calcula el subtotal de la linea (cantidad x costo unitario)
        public void CalculateSubtotal()
        {
            if (Quantity <= 0)
                throw new InvalidOperationException("La cantidad debe ser mayor a cero.");
            if (UnitCost < 0)
                throw new InvalidOperationException("El costo unitario no puede ser negativo.");
            Subtotal = Math.Round(Quantity * UnitCost, 2);
        }

        // Registrar mercaderia recibida de esta linea
        public void Receive(decimal quantity)
        {
            if (quantity <= 0)
                throw new InvalidOperationException("La cantidad recibida debe ser mayor a cero.");
            if (ReceivedQuantity + quantity > Quantity)
                throw new InvalidOperationException("No se puede recibir mas de lo pedido.");
            ReceivedQuantity += quantity;
        }

        public bool IsFullyReceived() => ReceivedQuantity >= Quantity;
    }
}
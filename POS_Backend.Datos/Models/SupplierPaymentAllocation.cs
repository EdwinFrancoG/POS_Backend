using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS_Backend.Datos.Models
{
    public class SupplierPaymentAllocation
    {
        [Key]
        public int Id { get; set; }

        public int SupplierPaymentId { get; set; }
        public int PurchaseOrderId { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }

        [ForeignKey("SupplierPaymentId")]
        public SupplierPayment SupplierPayment { get; set; } = null!;

        [ForeignKey("PurchaseOrderId")]
        public PurchaseOrder PurchaseOrder { get; set; } = null!;

        // ===== Reglas de negocio =====

        // Validaciones basicas antes de guardar (las llama el service)
        public void Validate()
        {
            if (SupplierPaymentId <= 0)
                throw new InvalidOperationException("Debe indicar el pago.");
            if (PurchaseOrderId <= 0)
                throw new InvalidOperationException("Debe indicar la orden de compra.");
            if (Amount <= 0)
                throw new InvalidOperationException("El monto asignado debe ser mayor a cero.");
        }

        // Validaciones contra el pago y la orden.
        // Llamar ANTES de agregar esta asignacion a payment.Allocations,
        // para que el monto disponible del pago no la cuente dos veces.
        public void ValidateAgainst(SupplierPayment payment, PurchaseOrder order)
        {
            Validate();

            if (payment.SupplierId != order.SupplierId)
                throw new InvalidOperationException("El pago y la orden deben ser del mismo proveedor.");

            // Reutiliza las reglas del pago y de la orden
            payment.ValidateAllocation(Amount);

            if (order.Status == PurchaseOrder.StatusDraft || order.Status == PurchaseOrder.StatusCancelled)
                throw new InvalidOperationException("No se puede pagar una orden en borrador o anulada.");
            if (Amount > order.Balance)
                throw new InvalidOperationException("El monto excede el saldo de la orden de compra.");
        }
    }
}
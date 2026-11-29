using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace POS_Backend.Datos.Models
{
    public class SupplierPayment
    {
        // Estados posibles del pago
        public const string StatusActive = "Activo";
        public const string StatusVoided = "Anulado";

        [Key]
        public int Id { get; set; }

        public string Number { get; set; } = string.Empty;
        public int SupplierId { get; set; }
        public DateTime Date { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }

        public string Method { get; set; } = string.Empty;

        public int? SourceLedgerAccountId { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = StatusActive;
        public string? VoidReason { get; set; }

        public int UserId { get; set; }

        [ForeignKey("SupplierId")]
        public Supplier Supplier { get; set; } = null!;

        public ICollection<SupplierPaymentAllocation> Allocations { get; set; } = new List<SupplierPaymentAllocation>();

        // Monto ya asignado a ordenes de compra (calculado, no se guarda en la base de datos)
        [NotMapped]
        public decimal AllocatedAmount => Allocations?.Sum(a => a.Amount) ?? 0;

        // Monto que todavia no se ha asignado a ninguna orden (calculado)
        [NotMapped]
        public decimal UnallocatedAmount => Amount - AllocatedAmount;

        // ===== Reglas de negocio =====

        // Un pago anulado no se puede modificar
        public bool CanEdit() => Status == StatusActive;

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Number))
                throw new InvalidOperationException("El numero del pago es obligatorio.");
            if (SupplierId <= 0)
                throw new InvalidOperationException("Debe indicar un proveedor.");
            if (Amount <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");
            if (string.IsNullOrWhiteSpace(Method))
                throw new InvalidOperationException("El metodo de pago es obligatorio.");
            if (AllocatedAmount > Amount)
                throw new InvalidOperationException("No se puede asignar mas de lo pagado.");
        }

        // Verifica que se pueda asignar un monto a una orden de compra
        public void ValidateAllocation(decimal amount)
        {
            if (Status != StatusActive)
                throw new InvalidOperationException("No se puede asignar un pago anulado.");
            if (amount <= 0)
                throw new InvalidOperationException("El monto a asignar debe ser mayor a cero.");
            if (amount > UnallocatedAmount)
                throw new InvalidOperationException("El monto excede lo disponible del pago.");
        }

        // Anular el pago: exige motivo
        public void Void(string reason)
        {
            if (Status == StatusVoided)
                throw new InvalidOperationException("El pago ya esta anulado.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new InvalidOperationException("Debe indicar el motivo de la anulacion.");
            Status = StatusVoided;
            VoidReason = reason;
        }
    }
}
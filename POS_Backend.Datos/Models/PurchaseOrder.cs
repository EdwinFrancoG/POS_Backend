using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS_Backend.Datos.Models
{
    public class PurchaseOrder
    {
        // Estados posibles de la orden
        public const string StatusDraft = "Borrador";
        public const string StatusApproved = "Aprobada";
        public const string StatusPartiallyReceived = "RecibidaParcial";
        public const string StatusReceived = "Recibida";
        public const string StatusCancelled = "Anulada";

        [Key]
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public int SupplierId { get; set; }
        public DateTime Date { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }
        public string Status { get; set; } = StatusDraft;

        [Column(TypeName = "decimal(18,2)")] public decimal Subtotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Tax { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Total { get; set; }

        public string? Notes { get; set; }
        public int? CreatedById { get; set; }
        public int? ApprovedById { get; set; }
        public DateTime? AprovedAt { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal AmountReceived { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal AmoutPaid { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; }

        [ForeignKey("SupplierId")]
        public Supplier Supplier { get; set; } = null!;
        public ICollection<PurchaseOrderLine> PurchaseOrderLines { get; set; } = new List<PurchaseOrderLine>();
        public ICollection<SupplierPaymentAllocation> PaymentAllocations { get; set; } = new List<SupplierPaymentAllocation>();

        // Saldo pendiente de pago (calculado, no se guarda en la base de datos)
        [NotMapped]
        public decimal Balance => Total - AmoutPaid;

        // ===== Reglas de negocio =====

        // Solo se puede editar mientras esta en borrador
        public bool CanEdit() => Status == StatusDraft;

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Number))
                throw new InvalidOperationException("El numero de la orden es obligatorio.");
            if (SupplierId <= 0)
                throw new InvalidOperationException("Debe indicar un proveedor.");
            if (Subtotal < 0 || Tax < 0 || Total < 0)
                throw new InvalidOperationException("Los montos no pueden ser negativos.");
            if (Total != Subtotal + Tax)
                throw new InvalidOperationException("El total debe ser igual a subtotal mas impuesto.");
            if (ExpectedDeliveryDate.HasValue && ExpectedDeliveryDate.Value < Date)
                throw new InvalidOperationException("La fecha de entrega no puede ser anterior a la fecha de la orden.");
        }

        // Aprobar: solo desde borrador y con total mayor a cero
        public void Approve(int userId)
        {
            if (Status != StatusDraft)
                throw new InvalidOperationException("Solo se puede aprobar una orden en borrador.");
            if (Total <= 0)
                throw new InvalidOperationException("No se puede aprobar una orden con total cero.");
            Status = StatusApproved;
            ApprovedById = userId;
            AprovedAt = DateTime.UtcNow;
        }

        // Registrar mercaderia recibida (monto). Actualiza el estado.
        public void RegisterReceipt(decimal amount)
        {
            if (Status != StatusApproved && Status != StatusPartiallyReceived)
                throw new InvalidOperationException("Solo se puede recibir una orden aprobada.");
            if (amount <= 0)
                throw new InvalidOperationException("El monto recibido debe ser mayor a cero.");
            if (AmountReceived + amount > Total)
                throw new InvalidOperationException("Lo recibido no puede superar el total de la orden.");

            AmountReceived += amount;
            Status = AmountReceived == Total ? StatusReceived : StatusPartiallyReceived;
        }

        // Registrar un pago al proveedor
        public void RegisterPayment(decimal amount)
        {
            if (Status == StatusDraft || Status == StatusCancelled)
                throw new InvalidOperationException("No se puede pagar una orden en borrador o anulada.");
            if (amount <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");
            if (amount > Balance)
                throw new InvalidOperationException("No se puede pagar mas de lo que se debe.");
            AmoutPaid += amount;
        }

        // Anular: no se permite si ya hay recepcion o pagos
        public void Cancel()
        {
            if (Status == StatusCancelled)
                throw new InvalidOperationException("La orden ya esta anulada.");
            if (AmountReceived > 0 || AmoutPaid > 0)
                throw new InvalidOperationException("No se puede anular una orden con recepciones o pagos.");
            Status = StatusCancelled;
        }
    }
}
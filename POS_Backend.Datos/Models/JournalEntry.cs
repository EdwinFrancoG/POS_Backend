using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace POS_Backend.Datos.Models
{
    public class JournalEntry
    {
        // Estados posibles del asiento
        public const string StatusDraft = "Borrador";
        public const string StatusPosted = "Contabilizado";
        public const string StatusReversed = "Reversado";

        [Key]
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string? Description { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Status { get; set; } = StatusDraft;

        public int? InvoiceId { get; set; }
        public int? PurchaseOrderId { get; set; }
        public int? PaymentId { get; set; }
        public int? InventoryMovementId { get; set; }
        public int? SupplierPaymentId { get; set; }
        public int? ReversedEntryId { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal TotalDebit { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal TotalCredit { get; set; }

        public int UserId { get; set; }

        public ICollection<JournalEntryLine> JournalEntryLines { get; set; }
            = new List<JournalEntryLine>();

        [ForeignKey("ReversedEntryId")]
        public JournalEntry? ReversedEntry { get; set; }

        // ===== Reglas de negocio =====

        // Solo se puede editar mientras esta en borrador
        public bool CanEdit() => Status == StatusDraft;

        // El asiento esta cuadrado cuando debito = credito
        public bool IsBalanced() => TotalDebit == TotalCredit;

        // Recalcula los totales a partir de las lineas
        public void CalculateTotals()
        {
            if (!CanEdit())
                throw new InvalidOperationException("Solo se puede recalcular un asiento en borrador.");
            TotalDebit = JournalEntryLines.Sum(l => l.Debit);
            TotalCredit = JournalEntryLines.Sum(l => l.Credit);
        }

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Number))
                throw new InvalidOperationException("El numero del asiento es obligatorio.");
            if (string.IsNullOrWhiteSpace(Source))
                throw new InvalidOperationException("El origen del asiento es obligatorio.");
            if (UserId <= 0)
                throw new InvalidOperationException("Debe indicar el usuario.");
            if (TotalDebit < 0 || TotalCredit < 0)
                throw new InvalidOperationException("Los totales no pueden ser negativos.");

            // Un asiento proviene de un solo documento origen
            var sources = new[] { InvoiceId, PurchaseOrderId, PaymentId, InventoryMovementId, SupplierPaymentId }
                .Count(x => x.HasValue);
            if (sources > 1)
                throw new InvalidOperationException("Un asiento no puede provenir de mas de un documento origen.");

            if (ReversedEntryId.HasValue && ReversedEntryId.Value == Id && Id != 0)
                throw new InvalidOperationException("Un asiento no puede reversar a si mismo.");
        }

        // Contabilizar: solo desde borrador, con al menos 2 lineas y cuadrado
        public void Post()
        {
            if (Status != StatusDraft)
                throw new InvalidOperationException("Solo se puede contabilizar un asiento en borrador.");
            if (JournalEntryLines.Count < 2)
                throw new InvalidOperationException("El asiento debe tener al menos dos lineas.");

            CalculateTotals();

            if (TotalDebit <= 0)
                throw new InvalidOperationException("El asiento no puede tener total cero.");
            if (!IsBalanced())
                throw new InvalidOperationException("El asiento no esta cuadrado: debito y credito deben ser iguales.");

            Status = StatusPosted;
        }

        // Marcar como reversado: solo un asiento contabilizado.
        // El service crea el asiento inverso y luego llama a este metodo.
        public void MarkAsReversed()
        {
            if (Status != StatusPosted)
                throw new InvalidOperationException("Solo se puede reversar un asiento contabilizado.");
            Status = StatusReversed;
        }
    }
}
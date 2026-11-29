using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS_Backend.Datos.Models
{
    public class JournalEntryLine
    {
        [Key]
        public int Id { get; set; }

        public int JournalEntryId { get; set; }
        public int LedgerAccountId { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal Debit { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Credit { get; set; }

        public string? Description { get; set; }

        [ForeignKey("JournalEntryId")]
        public JournalEntry JournalEntry { get; set; } = null!;

        [ForeignKey("LedgerAccountId")]
        public LedgerAccount LedgerAccount { get; set; } = null!;

        // Monto de la linea, sin importar si es debito o credito (calculado, no se guarda)
        [NotMapped]
        public decimal Amount => Debit > 0 ? Debit : Credit;

        // ===== Reglas de negocio =====

        public bool IsDebit() => Debit > 0;
        public bool IsCredit() => Credit > 0;

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (LedgerAccountId <= 0)
                throw new InvalidOperationException("Debe indicar la cuenta contable.");
            if (Debit < 0 || Credit < 0)
                throw new InvalidOperationException("Debito y credito no pueden ser negativos.");
            if (Debit > 0 && Credit > 0)
                throw new InvalidOperationException("Una linea no puede tener debito y credito a la vez.");
            if (Debit == 0 && Credit == 0)
                throw new InvalidOperationException("La linea debe tener un monto en debito o en credito.");
        }

        // Verifica que la cuenta acepte movimientos (el service carga la cuenta y la pasa)
        public void ValidateAccount(LedgerAccount account)
        {
            if (account.Id != LedgerAccountId)
                throw new InvalidOperationException("La cuenta no corresponde a la linea.");
            if (!account.CanPost())
                throw new InvalidOperationException(
                    $"La cuenta {account.Code} no acepta movimientos (esta inactiva o no permite registros).");
        }
    }
}
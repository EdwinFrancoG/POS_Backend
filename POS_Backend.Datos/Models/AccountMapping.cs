using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS_Backend.Datos.Models
{
    public class AccountMapping
    {
        [Key]
        public int Id { get; set; }

        // Concepto contable al que se asocia la cuenta (por ejemplo: "Ventas", "IVA", "Caja")
        public string Key { get; set; } = string.Empty;

        public int LedgerAccountId { get; set; }

        [ForeignKey("LedgerAccountId")]
        public LedgerAccount LedgerAccount { get; set; } = null!;

        // ===== Reglas de negocio =====

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Key))
                throw new InvalidOperationException("La clave del mapeo es obligatoria.");
            if (Key.Length > 100)
                throw new InvalidOperationException("La clave del mapeo no puede superar 100 caracteres.");
            if (LedgerAccountId <= 0)
                throw new InvalidOperationException("Debe indicar la cuenta contable.");
        }

        // Verifica que la cuenta pueda recibir movimientos (el service carga la cuenta y la pasa)
        public void ValidateAccount(LedgerAccount account)
        {
            if (account.Id != LedgerAccountId)
                throw new InvalidOperationException("La cuenta no corresponde al mapeo.");
            if (!account.CanPost())
                throw new InvalidOperationException(
                    $"La cuenta {account.Code} no acepta movimientos, no se puede usar en un mapeo.");
        }
    }
}
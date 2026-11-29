using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Mail;

namespace POS_Backend.Datos.Models
{
    public class Supplier
    {
        [Key]
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Rtn { get; set; }
        public string? ContactName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public int CreditDays { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
        public ICollection<SupplierPayment> SupplierPayments { get; set; } = new List<SupplierPayment>();

        // ===== Reglas de negocio =====

        // Solo un proveedor activo puede recibir ordenes de compra y pagos
        public bool CanBeUsed() => IsActive;

        // Validaciones antes de guardar (las llama el service)
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Code))
                throw new InvalidOperationException("El codigo del proveedor es obligatorio.");
            if (string.IsNullOrWhiteSpace(Name))
                throw new InvalidOperationException("El nombre del proveedor es obligatorio.");
            if (CreditDays < 0)
                throw new InvalidOperationException("Los dias de credito no pueden ser negativos.");

            // RTN de Honduras: 14 digitos (se aceptan guiones)
            if (!string.IsNullOrWhiteSpace(Rtn))
            {
                var digits = Rtn.Replace("-", "").Trim();
                if (digits.Length != 14 || !digits.All(char.IsDigit))
                    throw new InvalidOperationException("El RTN debe tener 14 digitos.");
            }

            if (!string.IsNullOrWhiteSpace(Email))
            {
                try { _ = new MailAddress(Email); }
                catch (FormatException)
                {
                    throw new InvalidOperationException("El correo electronico no es valido.");
                }
            }
        }

        // Desactivar: no se permite si tiene saldo pendiente.
        // El service calcula el saldo (ordenes no pagadas) y lo pasa.
        public void Deactivate(decimal pendingBalance)
        {
            if (!IsActive)
                throw new InvalidOperationException("El proveedor ya esta inactivo.");
            if (pendingBalance > 0)
                throw new InvalidOperationException("No se puede desactivar un proveedor con saldo pendiente.");
            IsActive = false;
        }

        public void Activate()
        {
            if (IsActive)
                throw new InvalidOperationException("El proveedor ya esta activo.");
            IsActive = true;
        }
    }
}
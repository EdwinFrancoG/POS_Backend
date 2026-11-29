using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using POS_Backend.Datos.Models;

public class LedgerAccount
{
    // Tipos de cuenta
    public const string TypeAsset = "Activo";
    public const string TypeLiability = "Pasivo";
    public const string TypeEquity = "Patrimonio";
    public const string TypeIncome = "Ingreso";
    public const string TypeExpense = "Gasto";

    // Naturaleza de la cuenta
    public const string NatureDebit = "Deudora";
    public const string NatureCredit = "Acreedora";

    [Key]
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;
    public string Nature { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool AllowsPosting { get; set; }
    public bool IsActive { get; set; } = true;

    public int? ParentAccountId { get; set; }

    [ForeignKey("ParentAccountId")]
    public LedgerAccount? ParentAccount { get; set; }

    [InverseProperty("ParentAccount")]
    public ICollection<LedgerAccount> SubAccounts { get; set; }
        = new List<LedgerAccount>();

    public ICollection<JournalEntryLine> JournalEntryLines { get; set; }
        = new List<JournalEntryLine>();

    public ICollection<AccountMapping> AccountMappings { get; set; }
        = new List<AccountMapping>();

    // ===== Reglas de negocio =====

    // Solo se puede registrar movimientos en cuentas activas que permiten movimientos
    public bool CanPost() => IsActive && AllowsPosting;

    // Validaciones antes de guardar (las llama el service)
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Code))
            throw new InvalidOperationException("El codigo de la cuenta es obligatorio.");
        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("El nombre de la cuenta es obligatorio.");
        if (Level < 1)
            throw new InvalidOperationException("El nivel de la cuenta debe ser mayor o igual a 1.");

        if (Type != TypeAsset && Type != TypeLiability && Type != TypeEquity &&
            Type != TypeIncome && Type != TypeExpense)
            throw new InvalidOperationException("El tipo de cuenta no es valido.");

        if (Nature != NatureDebit && Nature != NatureCredit)
            throw new InvalidOperationException("La naturaleza debe ser Deudora o Acreedora.");

        if (ParentAccountId.HasValue && ParentAccountId.Value == Id && Id != 0)
            throw new InvalidOperationException("Una cuenta no puede ser su propia cuenta padre.");
    }

    // Valida la relacion con la cuenta padre (el service carga el padre y lo pasa)
    public void ValidateParent(LedgerAccount parent)
    {
        if (parent.Id == Id && Id != 0)
            throw new InvalidOperationException("Una cuenta no puede ser su propia cuenta padre.");
        if (parent.AllowsPosting)
            throw new InvalidOperationException("Una cuenta que permite movimientos no puede tener subcuentas.");
        if (!parent.IsActive)
            throw new InvalidOperationException("La cuenta padre esta inactiva.");
        if (Level != parent.Level + 1)
            throw new InvalidOperationException("El nivel debe ser el nivel del padre mas uno.");
    }

    // Desactivar: no se permite si tiene movimientos o subcuentas activas.
    // El service consulta la base de datos y pasa los resultados.
    public void Deactivate(bool hasMovements, bool hasActiveSubAccounts)
    {
        if (!IsActive)
            throw new InvalidOperationException("La cuenta ya esta inactiva.");
        if (hasMovements)
            throw new InvalidOperationException("No se puede desactivar una cuenta con movimientos.");
        if (hasActiveSubAccounts)
            throw new InvalidOperationException("No se puede desactivar una cuenta con subcuentas activas.");
        IsActive = false;
    }
}
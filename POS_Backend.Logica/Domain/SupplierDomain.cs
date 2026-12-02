using System.Net.Mail;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Logica.Domain;
public class SupplierDomain
{
    private const int CodeMaxLength = 20;
    private const int NameMaxLength = 150;
    private const int RtnLength = 14;
    private const int CreditDaysMin = 0;
    private const int CreditDaysMax = 365;

    public SupplierRequest Normalize(SupplierRequest request) => request with
    {
        Code = (request.Code ?? string.Empty).Trim().ToUpperInvariant(),
        Name = (request.Name ?? string.Empty).Trim(),
        Rtn = NormalizeRtn(request.Rtn),
        ContactName = TextHelper.CleanText(request.ContactName),
        Phone = TextHelper.CleanText(request.Phone),
        Email = TextHelper.CleanText(request.Email)?.ToLowerInvariant(),
        Address = TextHelper.CleanText(request.Address)
    };

    public string VerifyData(SupplierRequest data, bool codeExists, bool rtnExists)
    {
        var errors = GetFormatErrors(data);

        if (errors.Count == 0)
            errors = GetDuplicateErrors(data, codeExists, rtnExists);

        return ServiceResponse.FromErrors(errors);
    }

    private static List<string> GetFormatErrors(SupplierRequest data)
    {
        var errors = new List<string>();

        if (data.Code.Length == 0)
            errors.Add("El código es obligatorio.");
        else if (data.Code.Length > CodeMaxLength)
            errors.Add($"El código no puede pasar de {CodeMaxLength} caracteres.");

        if (data.Name.Length == 0)
            errors.Add("El nombre es obligatorio.");
        else if (data.Name.Length > NameMaxLength)
            errors.Add($"El nombre no puede pasar de {NameMaxLength} caracteres.");

        if (data.Rtn is not null && data.Rtn.Length != RtnLength)
            errors.Add($"El RTN debe tener {RtnLength} dígitos.");

        if (data.Email is not null && !IsValidEmail(data.Email))
            errors.Add("El correo no tiene un formato válido.");

        if (data.CreditDays < CreditDaysMin || data.CreditDays > CreditDaysMax)
            errors.Add($"Los días de crédito deben estar entre {CreditDaysMin} y {CreditDaysMax}.");

        return errors;
    }

    private static List<string> GetDuplicateErrors(SupplierRequest data, bool codeExists, bool rtnExists)
    {
        var errors = new List<string>();

        if (codeExists)
            errors.Add($"Ya existe un proveedor con el código '{data.Code}'.");

        if (rtnExists)
            errors.Add("Ya existe un proveedor registrado con ese RTN.");

        return errors;
    }

    private static string? NormalizeRtn(string? rtn) =>
        string.IsNullOrWhiteSpace(rtn) ? null : new string(rtn.Where(char.IsDigit).ToArray());

    private static bool IsValidEmail(string email)
    {
        try { return new MailAddress(email).Address == email; }
        catch (FormatException) { return false; }
    }
}
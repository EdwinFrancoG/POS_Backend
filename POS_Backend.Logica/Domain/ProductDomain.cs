using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Logica.Domain;

public record ProductReferenceFacts(
    bool CodeExists,
    bool BarcodeExists,
    bool CategoryExists,
    bool SupplierExists);

public class ProductDomain
{
    private const int CodeMaxLength = 50;
    private const int BarcodeMaxLength = 50;
    private const int NameMaxLength = 75;
    private const int DescriptionMaxLength = 500;
    private const int UnitOfMeasureMaxLength = 20;
    private const decimal TaxRateMin = 0;
    private const decimal TaxRateMax = 100;

    public ProductRequest Normalize(ProductRequest request) => request with
    {
        Code = (request.Code ?? string.Empty).Trim(),
        Barcode = TextHelper.CleanText(request.Barcode),
        Name = (request.Name ?? string.Empty).Trim(),
        Description = TextHelper.CleanText(request.Description),
        UnitOfMeasure = (request.UnitOfMeasure ?? string.Empty).Trim()
    };

    public string VerifyData(ProductRequest data, ProductReferenceFacts facts)
    {
        var errors = GetFormatErrors(data);

        if (errors.Count == 0)
            errors = GetReferenceErrors(facts);

        return ServiceResponse.FromErrors(errors);
    }

    private static List<string> GetFormatErrors(ProductRequest data)
    {
        var errors = new List<string>();

        if (data.Code.Length == 0)
            errors.Add("El código es obligatorio.");
        else if (data.Code.Length > CodeMaxLength)
            errors.Add($"El código no puede pasar de {CodeMaxLength} caracteres.");

        if (data.Barcode is { Length: > BarcodeMaxLength })
            errors.Add($"El código de barras no puede pasar de {BarcodeMaxLength} caracteres.");

        if (data.Name.Length == 0)
            errors.Add("El nombre es obligatorio.");
        else if (data.Name.Length > NameMaxLength)
            errors.Add($"El nombre no puede pasar de {NameMaxLength} caracteres.");

        if (data.Description is { Length: > DescriptionMaxLength })
            errors.Add($"La descripción no puede pasar de {DescriptionMaxLength} caracteres.");

        if (data.UnitOfMeasure.Length == 0)
            errors.Add("La unidad de medida es obligatoria.");
        else if (data.UnitOfMeasure.Length > UnitOfMeasureMaxLength)
            errors.Add($"La unidad de medida no puede pasar de {UnitOfMeasureMaxLength} caracteres.");

        if (data.SalePrice <= 0)
            errors.Add("El precio de venta debe ser mayor a 0.");

        if (data.AverageCost < 0)
            errors.Add("El costo no puede ser negativo.");

        if (data.TaxRate < TaxRateMin || data.TaxRate > TaxRateMax)
            errors.Add($"El impuesto debe estar entre {TaxRateMin} y {TaxRateMax}.");

        if (data.Stock < 0)
            errors.Add("El stock no puede ser negativo.");

        if (data.MinimumStock < 0)
            errors.Add("El stock mínimo no puede ser negativo.");

        return errors;
    }

    private static List<string> GetReferenceErrors(ProductReferenceFacts facts)
    {
        var errors = new List<string>();

        if (facts.CodeExists)
            errors.Add("Ya existe un producto con ese código.");

        if (facts.BarcodeExists)
            errors.Add("Ya existe un producto con ese código de barras.");

        if (!facts.CategoryExists)
            errors.Add("La categoría no existe.");

        if (!facts.SupplierExists)
            errors.Add("El proveedor no existe.");

        return errors;
    }
}
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Logica.Domain;

// Datos de la base de datos que el Domain necesita para validar una factura.
// Los consulta InvoiceService y se los pasa al Domain, así el Domain no toca la BD.
public record InvoiceCreationFacts(
    Customers? Customer,
    bool UserIsActive,
    IReadOnlyDictionary<int, Product> Products,
    InvoiceNumberRanges? NumberRange,
    decimal CustomerPendingBalance);

// Reglas de negocio de las facturas.
public class InvoiceDomain
{
    private const int NotesMaxLength = 500;
    private const int VoidReasonMaxLength = 250;
    private const int DescriptionMaxLength = 250;
    private const int NumberDigits = 8;

    public InvoiceRequest Normalize(InvoiceRequest request) => request with
    {
        PaymentTerm = (request.PaymentTerm ?? string.Empty).Trim(),
        Notes = TextHelper.CleanText(request.Notes),
        Lines = request.Lines ?? new List<InvoiceLineRequest>()
    };

    // ===== Crear =====

    public string VerifyCreation(InvoiceRequest data, InvoiceCreationFacts facts)
    {
        var errors = GetRequestErrors(data);

        if (errors.Count == 0)
            errors = GetReferenceErrors(data, facts);

        if (errors.Count == 0)
            errors = GetCreditErrors(data, facts);

        return ServiceResponse.FromErrors(errors);
    }

    // Arma la factura con sus líneas y totales. El número se asigna con AssignNumber.
    public Invoices BuildInvoice(InvoiceRequest data, InvoiceCreationFacts facts, DateTime now)
    {
        var term = ParsePaymentTerm(data.PaymentTerm)!.Value;
        var lines = data.Lines.Select(l => BuildLine(l, facts.Products[l.ProductId])).ToList();

        var invoice = new Invoices
        {
            InvoiceNumberRangeId = facts.NumberRange!.Id,
            CustomerId = data.CustomerId,
            UserId = data.UserId,
            Date = now,
            PaymentTerm = term,
            Notes = data.Notes,
            InvoiceLines = lines,

            Subtotal = Round(lines.Sum(l => l.Quantity * l.UnitPrice)),
            Discount = Round(lines.Sum(l => l.Discount)),
            ExemptAmount = Round(lines.Where(l => l.TaxRate == 0).Sum(NetAmount)),
            TaxableAmount = Round(lines.Where(l => l.TaxRate > 0).Sum(NetAmount)),
            Tax = Round(lines.Sum(l => l.Tax))
        };

        invoice.Total = invoice.ExemptAmount + invoice.TaxableAmount + invoice.Tax;

        if (term == PaymentTerm.Contado)
        {
            // Se cobra en el momento.
            invoice.Status = InvoiceStatus.Pagada;
            invoice.Balance = 0;
        }
        else
        {
            invoice.Status = InvoiceStatus.Emitida;
            invoice.Balance = invoice.Total;
            invoice.DueDate = now.Date.AddDays(facts.Customer!.CreditDays);
        }

        return invoice;
    }

    // Toma el siguiente correlativo del rango CAI y lo marca como usado.
    public void AssignNumber(Invoices invoice, InvoiceNumberRanges range)
    {
        var next = NextNumber(range);
        range.CurrentNumber = next;
        invoice.InvoiceNumber = $"{range.Prefix}{next.ToString().PadLeft(NumberDigits, '0')}";
    }

    // Un rango sirve si está activo, no venció y le quedan números.
    public bool IsRangeUsable(InvoiceNumberRanges range, DateTime now) =>
        range.IsActive
        && (range.IssueDeadline is null || range.IssueDeadline.Value.Date >= now.Date)
        && NextNumber(range) <= range.EndNumber;

    // ===== Anular =====

    public string VerifyVoid(Invoices invoice, VoidInvoiceRequest request, bool hasPayments)
    {
        var errors = new List<string>();
        var reason = TextHelper.CleanText(request.Reason);

        if (invoice.Status == InvoiceStatus.Anulada)
            errors.Add("La factura ya está anulada.");

        if (hasPayments)
            errors.Add("No se puede anular una factura que tiene pagos registrados.");

        if (reason is null)
            errors.Add("El motivo de anulación es obligatorio.");
        else if (reason.Length > VoidReasonMaxLength)
            errors.Add($"El motivo de anulación no puede pasar de {VoidReasonMaxLength} caracteres.");

        if (request.UserId <= 0)
            errors.Add("El usuario es obligatorio.");

        return ServiceResponse.FromErrors(errors);
    }

    public void MarkAsVoided(Invoices invoice, VoidInvoiceRequest request)
    {
        invoice.Status = InvoiceStatus.Anulada;
        invoice.Balance = 0;
        invoice.VoidReason = TextHelper.CleanText(request.Reason);
    }

    public static PaymentTerm? ParsePaymentTerm(string? value) =>
        Enum.TryParse<PaymentTerm>(value, ignoreCase: true, out var term) && Enum.IsDefined(term)
            ? term
            : null;

    // ===== Validaciones internas =====

    private static List<string> GetRequestErrors(InvoiceRequest data)
    {
        var errors = new List<string>();

        if (data.CustomerId <= 0)
            errors.Add("El cliente es obligatorio.");

        if (data.UserId <= 0)
            errors.Add("El usuario es obligatorio.");

        if (ParsePaymentTerm(data.PaymentTerm) is null)
            errors.Add("La condición de pago debe ser 'Contado' o 'Credito'.");

        if (data.Notes is { Length: > NotesMaxLength })
            errors.Add($"Las notas no pueden pasar de {NotesMaxLength} caracteres.");

        if (data.Lines.Count == 0)
            errors.Add("La factura debe tener al menos una línea.");

        for (var i = 0; i < data.Lines.Count; i++)
        {
            var line = data.Lines[i];
            var n = i + 1;

            if (line.ProductId <= 0)
                errors.Add($"Línea {n}: el producto es obligatorio.");

            if (line.Quantity <= 0)
                errors.Add($"Línea {n}: la cantidad debe ser mayor a 0.");

            if (line.Discount < 0)
                errors.Add($"Línea {n}: el descuento no puede ser negativo.");
        }

        if (data.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1))
            errors.Add("Un producto no puede repetirse en la factura; suma la cantidad en una sola línea.");

        return errors;
    }

    private static List<string> GetReferenceErrors(InvoiceRequest data, InvoiceCreationFacts facts)
    {
        var errors = new List<string>();

        if (facts.Customer is null)
            errors.Add("El cliente no existe.");
        else if (!facts.Customer.IsActive)
            errors.Add("El cliente está inactivo.");

        if (!facts.UserIsActive)
            errors.Add("El usuario no existe o está inactivo.");

        if (facts.NumberRange is null)
            errors.Add("No hay un rango de facturación (CAI) activo, vigente y con números disponibles.");

        for (var i = 0; i < data.Lines.Count; i++)
        {
            var line = data.Lines[i];
            var n = i + 1;

            if (!facts.Products.TryGetValue(line.ProductId, out var product))
            {
                errors.Add($"Línea {n}: el producto {line.ProductId} no existe.");
                continue;
            }

            if (!product.IsActive)
                errors.Add($"Línea {n}: el producto '{product.Name}' está inactivo.");

            if (product.Stock < line.Quantity)
                errors.Add($"Línea {n}: no hay stock suficiente de '{product.Name}' (disponible: {product.Stock}).");

            if (line.Discount > line.Quantity * product.SalePrice)
                errors.Add($"Línea {n}: el descuento no puede ser mayor al importe de la línea.");
        }

        return errors;
    }

    private static List<string> GetCreditErrors(InvoiceRequest data, InvoiceCreationFacts facts)
    {
        var errors = new List<string>();

        if (ParsePaymentTerm(data.PaymentTerm) != PaymentTerm.Credito)
            return errors;

        var customer = facts.Customer!;

        if (customer.CreditDays <= 0 || customer.CreditLimit <= 0)
        {
            errors.Add("El cliente no tiene crédito autorizado.");
            return errors;
        }

        var total = data.Lines.Sum(l => BuildLine(l, facts.Products[l.ProductId]).Total);
        var available = customer.CreditLimit - facts.CustomerPendingBalance;

        if (total > available)
            errors.Add($"La factura ({total:N2}) supera el crédito disponible del cliente ({available:N2}).");

        return errors;
    }

    // ===== Cálculos =====

    private static InvoiceLines BuildLine(InvoiceLineRequest request, Product product)
    {
        var line = new InvoiceLines
        {
            ProductId = product.Id,
            Description = Truncate(product.Name, DescriptionMaxLength),
            Quantity = request.Quantity,
            UnitPrice = product.SalePrice,
            Discount = Round(request.Discount),
            TaxRate = product.TaxRate,
            UnitCost = product.AverageCost
        };

        var net = NetAmount(line);
        line.Tax = Round(net * line.TaxRate / 100m);
        line.Total = Round(net + line.Tax);

        return line;
    }

    private static decimal NetAmount(InvoiceLines line) => line.Quantity * line.UnitPrice - line.Discount;

    private static long NextNumber(InvoiceNumberRanges range) =>
        Math.Max(range.CurrentNumber + 1, range.StartNumber);

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}

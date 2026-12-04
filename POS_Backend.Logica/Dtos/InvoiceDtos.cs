namespace POS_Backend.Logica.Dtos;

// ===== Lo que envía el cliente =====

// El precio, el impuesto y la descripción salen del producto en la base de datos,
// así el cliente no puede cambiar el precio de venta.
public record InvoiceLineRequest(
    int ProductId,
    decimal Quantity,
    decimal Discount);

// PaymentTerm: "Contado" o "Credito".
// El número de factura se toma del rango CAI activo y vigente.
public record InvoiceRequest(
    int CustomerId,
    string PaymentTerm,
    int UserId,
    string? Notes,
    List<InvoiceLineRequest> Lines);

public record VoidInvoiceRequest(
    string? Reason,
    int UserId);

// ===== Lo que devuelve la API =====

public record InvoiceLineDto(
    int Id,
    int ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal TaxRate,
    decimal Tax,
    decimal Total);

public record InvoiceDto(
    int Id,
    string InvoiceNumber,
    string? Cai,
    DateTime Date,
    DateTime? DueDate,
    string PaymentTerm,
    string Status,
    int CustomerId,
    string CustomerName,
    int UserId,
    decimal Subtotal,
    decimal Discount,
    decimal ExemptAmount,
    decimal TaxableAmount,
    decimal Tax,
    decimal Total,
    decimal Balance,
    string? Notes,
    string? VoidReason,
    List<InvoiceLineDto> Lines);

using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers;

[ApiController]
[Route("api/facturas")]
public class InvoicesController : ApiControllerBase
{
    private readonly IInvoiceService _invoiceService;

    public InvoicesController(IInvoiceService invoiceService) => _invoiceService = invoiceService;

    // GET: api/facturas?from=2026-12-01&to=2026-12-31&customerId=1&status=Emitida
    [HttpGet]
    public async Task<ActionResult<List<InvoiceDto>>> GetAll(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int? customerId, [FromQuery] string? status, CancellationToken ct)
        => Ok(await _invoiceService.GetAllAsync(from, to, customerId, status, ct));

    // GET: api/facturas/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> GetById(int id, CancellationToken ct)
    {
        var invoice = await _invoiceService.GetByIdAsync(id, ct);

        if (invoice is null)
            return NotFound();

        return Ok(invoice);
    }

    // POST: api/facturas
    [HttpPost]
    public async Task<IActionResult> Create(InvoiceRequest request, CancellationToken ct)
        => ToActionResult(await _invoiceService.CreateAsync(request, ct));

    // POST: api/facturas/5/anular
    [HttpPost("{id:int}/anular")]
    public async Task<IActionResult> Void(int id, VoidInvoiceRequest request, CancellationToken ct)
        => ToActionResult(await _invoiceService.VoidAsync(id, request, ct));
}

using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers;

[ApiController]
[Route("api/proveedores")]
public class SupplierController : ApiControllerBase
{
    private readonly ISupplierService _supplierService;

    public SupplierController(ISupplierService supplierService) => _supplierService = supplierService;

    [HttpGet]
    public async Task<ActionResult<List<SupplierDto>>> GetAll(
        [FromQuery] bool onlyActive = true, CancellationToken ct = default)
        => Ok(await _supplierService.GetAllAsync(onlyActive, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplierDto>> GetById(int id, CancellationToken ct)
    {
        var supplier = await _supplierService.GetByIdAsync(id, ct);

        if (supplier is null)
            return NotFound();

        return Ok(supplier);
    }

    [HttpPost]
    public async Task<IActionResult> Create(SupplierRequest request, CancellationToken ct)
        => ToActionResult(await _supplierService.CreateAsync(request, ct));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SupplierRequest request, CancellationToken ct)
        => ToActionResult(await _supplierService.UpdateAsync(id, request, ct));

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
        => ToActionResult(await _supplierService.DeactivateAsync(id, ct));

    [HttpPatch("{id:int}/activar")]
    public async Task<IActionResult> Activate(int id, CancellationToken ct)
        => ToActionResult(await _supplierService.ActivateAsync(id, ct));
}
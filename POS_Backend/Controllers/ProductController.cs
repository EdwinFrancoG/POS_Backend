using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers;

//Movida la logica de Interfaces de Servicio a POS_Backend.Logica/Interfaces

[ApiController]
[Route("api/productos")]
public class ProductController : ApiControllerBase
{
    private readonly IProductService _productService;
    
    public ProductController(IProductService productService) => _productService = productService;

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll(
        [FromQuery] bool onlyActive = true, CancellationToken ct = default)
        => Ok(await _productService.GetAllAsync(onlyActive, ct));

    [HttpGet("buscar")]
    public async Task<ActionResult<List<ProductDto>>> Search(
        [FromQuery] string? text, CancellationToken ct)
        => Ok(await _productService.SearchAsync(text, ct));

    [HttpGet("stock-bajo")]
    public async Task<ActionResult<List<ProductDto>>> GetLowStock(CancellationToken ct)
        => Ok(await _productService.GetLowStockAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct)
    {
        var product = await _productService.GetByIdAsync(id, ct);

        if (product is null)
            return NotFound();

        return Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductRequest request, CancellationToken ct)
        => ToActionResult(await _productService.CreateAsync(request, ct));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request, CancellationToken ct)
        => ToActionResult(await _productService.UpdateAsync(id, request, ct));

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
        => ToActionResult(await _productService.DeactivateAsync(id, ct));

    [HttpPatch("{id:int}/activar")]
    public async Task<IActionResult> Activate(int id, CancellationToken ct)
        => ToActionResult(await _productService.ActivateAsync(id, ct));
}
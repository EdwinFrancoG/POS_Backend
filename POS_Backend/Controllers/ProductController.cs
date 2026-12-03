using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        // GET: api/Products
        [HttpGet]
        public async Task<IActionResult> GetProducts(
            [FromQuery] bool onlyActive = true,
            CancellationToken ct = default)
        {
            var products = await _productService.GetAllAsync(onlyActive, ct);
            return Ok(products);
        }

        // GET: api/Products/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetProduct(
            int id, CancellationToken ct = default)
        {
            var product = await _productService.GetByIdAsync(id, ct);

            if (product == null)
                return NotFound();

            return Ok(product);
        }

        // GET: api/Products/search?text=nombre
        [HttpGet("search")]
        public async Task<IActionResult> SearchProducts(
            [FromQuery] string? text,
            CancellationToken ct = default)
        {
            var products = await _productService.SearchAsync(text, ct);
            return Ok(products);
        }

        // GET: api/Products/low-stock
        [HttpGet("low-stock")]
        public async Task<IActionResult> GetLowStock(
            CancellationToken ct = default)
        {
            var products = await _productService.GetLowStockAsync(ct);
            return Ok(products);
        }

        // POST: api/Products
        [HttpPost]
        public async Task<IActionResult> PostProduct(
            ProductRequest request, CancellationToken ct = default)
        {
            var response = await _productService.CreateAsync(request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return StatusCode(201, response);
        }

        // PUT: api/Products/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProduct(
            int id, ProductRequest request, CancellationToken ct = default)
        {
            var response = await _productService.UpdateAsync(id, request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }

        // PUT: api/Products/5/activate
        [HttpPut("{id}/activate")]
        public async Task<IActionResult> ActivateProduct(
            int id, CancellationToken ct = default)
        {
            var response = await _productService.ActivateAsync(id, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }

        // PUT: api/Products/5/deactivate
        [HttpPut("{id}/deactivate")]
        public async Task<IActionResult> DeactivateProduct(
            int id, CancellationToken ct = default)
        {
            var response = await _productService.DeactivateAsync(id, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }
    }
}
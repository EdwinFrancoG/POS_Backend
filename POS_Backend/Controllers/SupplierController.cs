using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SuppliersController : ControllerBase
    {
        private readonly ISupplierService _supplierService;

        public SuppliersController(ISupplierService supplierService)
        {
            _supplierService = supplierService;
        }

        // GET: api/Suppliers
        [HttpGet]
        public async Task<IActionResult> GetSuppliers(
            [FromQuery] bool onlyActive = true,
            CancellationToken ct = default)
        {
            var suppliers = await _supplierService.GetAllAsync(onlyActive, ct);
            return Ok(suppliers);
        }

        // GET: api/Suppliers/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplier(
            int id, CancellationToken ct = default)
        {
            var supplier = await _supplierService.GetByIdAsync(id, ct);

            if (supplier == null)
                return NotFound();

            return Ok(supplier);
        }

        // POST: api/Suppliers
        [HttpPost]
        public async Task<IActionResult> PostSupplier(
            SupplierRequest request, CancellationToken ct = default)
        {
            var response = await _supplierService.CreateAsync(request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return StatusCode(201, response);
        }

        // PUT: api/Suppliers/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutSupplier(
            int id, SupplierRequest request, CancellationToken ct = default)
        {
            var response = await _supplierService.UpdateAsync(id, request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }

        // PUT: api/Suppliers/5/activate
        [HttpPut("{id}/activate")]
        public async Task<IActionResult> ActivateSupplier(
            int id, CancellationToken ct = default)
        {
            var response = await _supplierService.ActivateAsync(id, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }

        // PUT: api/Suppliers/5/deactivate
        [HttpPut("{id}/deactivate")]
        public async Task<IActionResult> DeactivateSupplier(
            int id, CancellationToken ct = default)
        {
            var response = await _supplierService.DeactivateAsync(id, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }
    }
}
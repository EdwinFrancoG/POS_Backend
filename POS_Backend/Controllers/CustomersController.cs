using Microsoft.AspNetCore.Mvc;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Services;

namespace POS_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomersController : ControllerBase
    {
        private readonly CustomerService _customerService;

        public CustomersController(CustomerService customerService)
        {
            _customerService = customerService;
        }

        // GET: api/Customers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Customers>>> GetCustomers(
            [FromQuery] bool soloActivos = true)
        {
            var clientes = await _customerService.ObtenerTodos(soloActivos);
            return Ok(clientes);
        }

        // GET: api/Customers/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Customers>> GetCustomer(int id)
        {
            var cliente = await _customerService.ObtenerPorId(id);

            if (cliente == null)
                return NotFound("El cliente no existe");

            return Ok(cliente);
        }

        // GET: api/Customers/buscar?texto=nombre
        [HttpGet("buscar")]
        public async Task<IActionResult> Buscar(string texto)
        {
            var clientes = await _customerService.Buscar(texto);
            return Ok(clientes);
        }

        // POST: api/Customers
        [HttpPost]
        public async Task<IActionResult> PostCustomer(Customers cliente)
        {
            var response = await _customerService.Crear(cliente);

            if (response != "OK")
                return BadRequest(response);

            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = cliente.Id },
                cliente);
        }

        // PUT: api/Customers/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCustomer(int id, Customers cliente)
        {
            if (id != cliente.Id)
                return BadRequest("El ID no coincide");

            var response = await _customerService.Actualizar(cliente);

            if (response != "OK")
                return BadRequest(response);

            return NoContent();
        }

        // PUT: api/Customers/5/estado?activo=false
        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(
            int id, [FromQuery] bool activo)
        {
            var response = await _customerService.CambiarEstado(id, activo);

            if (response != "OK")
                return BadRequest(response);

            return Ok(response);
        }
    }
}
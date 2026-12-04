using Microsoft.AspNetCore.Mvc;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Services;

namespace POS_Backend.Controllers;

[ApiController]
[Route("api/clientes")]
public class CustomerController : ApiControllerBase
{
    private readonly CustomerService _customerService;

    public CustomerController(CustomerService customerService) => _customerService = customerService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Customers>>> GetAll(
        [FromQuery] bool soloActivos = true)
        => Ok(await _customerService.ObtenerTodos(soloActivos));

    [HttpGet("buscar")]
    public async Task<ActionResult<IEnumerable<Customers>>> Search(
        [FromQuery] string texto)
        => Ok(await _customerService.Buscar(texto));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Customers>> GetById(int id)
    {
        var customer = await _customerService.ObtenerPorId(id);

        if (customer is null)
            return NotFound();

        return Ok(customer);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Customers customer)
        => ToActionResult(await _customerService.Crear(customer));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Customers customer)
    {
        customer.Id = id;
        return ToActionResult(await _customerService.Actualizar(customer));
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Deactivate(int id)
        => ToActionResult(await _customerService.CambiarEstado(id, false));

    [HttpPatch("{id:int}/activar")]
    public async Task<IActionResult> Activate(int id)
        => ToActionResult(await _customerService.CambiarEstado(id, true));
}
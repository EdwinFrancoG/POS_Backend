using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService) => _categoryService = categoryService;

    // GET: api/Categories?onlyActive=true
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(
        [FromQuery] bool onlyActive = true, CancellationToken ct = default)
        => Ok(await _categoryService.GetAllAsync(onlyActive, ct));

    // GET: api/Categories/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDto>> GetById(int id, CancellationToken ct)
    {
        var category = await _categoryService.GetByIdAsync(id, ct);

        if (category is null)
            return NotFound();

        return Ok(category);
    }

    // POST: api/Categories
    [HttpPost]
    public async Task<IActionResult> Create(CategoryRequest request, CancellationToken ct)
    {
        var response = await _categoryService.CreateAsync(request, ct);

        if (!ServiceResponse.IsOk(response))
            return BadRequest(response);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    // PUT: api/Categories/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CategoryRequest request, CancellationToken ct)
        => ToActionResult(await _categoryService.UpdateAsync(id, request, ct));

    // PATCH: api/Categories/5/desactivar
    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct)
        => ToActionResult(await _categoryService.DeactivateAsync(id, ct));

    // PATCH: api/Categories/5/activar
    [HttpPatch("{id:int}/activar")]
    public async Task<IActionResult> Activate(int id, CancellationToken ct)
        => ToActionResult(await _categoryService.ActivateAsync(id, ct));
}

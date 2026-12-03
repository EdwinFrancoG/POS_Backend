using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Services;

namespace POS_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly CategoryService _categoryService;

        public CategoriesController(CategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET: api/Categories
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            var categorias = await _categoryService.GetCategories();
            return Ok(categorias);
        }

        // POST: api/Categories
        [HttpPost]
        public async Task<IActionResult> PostCategory(Category category)
        {
            var response = await _categoryService.insertCategory(category);

            if (response != "OK")
                return BadRequest(response);

            return StatusCode(201, category);
        }
    }
}
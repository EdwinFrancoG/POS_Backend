using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class JournalEntryController : ControllerBase
    {
        private readonly IJournalEntryService _journalEntryService;

        public JournalEntryController(IJournalEntryService journalEntryService)
        {
            _journalEntryService = journalEntryService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            CancellationToken ct)
        {
            var entries = await _journalEntryService.GetAllAsync(fromDate, toDate, ct);
            return Ok(entries);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
        {
            var entry = await _journalEntryService.GetByIdAsync(id, ct);

            if (entry == null)
                return NotFound($"No existe el asiento con id {id}.");

            return Ok(entry);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] JournalEntryRequest request,
            CancellationToken ct)
        {
            var response = await _journalEntryService.CreateAsync(request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return StatusCode(201, response);
        }

        [HttpPost("{id}/void")]
        public async Task<IActionResult> Void(
            int id,
            [FromBody] VoidJournalEntryRequest request,
            CancellationToken ct)
        {
            var response = await _journalEntryService.VoidAsync(id, request, ct);

            if (!ServiceResponse.IsOk(response))
                return BadRequest(response);

            return Ok(response);
        }
    }
}
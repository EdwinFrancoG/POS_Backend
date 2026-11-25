using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Controllers;

[ApiController]
[Route("api/asientos")]
public class JournalEntryController : ApiControllerBase
{
    private readonly IJournalEntryService _journalEntryService;

    public JournalEntryController(IJournalEntryService journalEntryService) =>
        _journalEntryService = journalEntryService;

    [HttpGet]
    public async Task<ActionResult<List<JournalEntryDto>>> GetAll(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        => Ok(await _journalEntryService.GetAllAsync(from, to, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<JournalEntryDto>> GetById(int id, CancellationToken ct)
    {
        var entry = await _journalEntryService.GetByIdAsync(id, ct);

        if (entry is null)
            return NotFound();

        return Ok(entry);
    }

    [HttpPost]
    public async Task<IActionResult> Create(JournalEntryRequest request, CancellationToken ct)
        => ToActionResult(await _journalEntryService.CreateAsync(request, ct));

    [HttpPost("{id:int}/anular")]
    public async Task<IActionResult> Void(int id, VoidJournalEntryRequest request, CancellationToken ct)
        => ToActionResult(await _journalEntryService.VoidAsync(id, request, ct));
}
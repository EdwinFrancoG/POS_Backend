using Microsoft.AspNetCore.Mvc;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult ToActionResult(string response)
    {
        if (ServiceResponse.IsOk(response))
            return Ok(response);

        return BadRequest(response);
    }
}

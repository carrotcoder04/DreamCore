using Microsoft.AspNetCore.Mvc;

namespace DreamCore.Controllers;

public class Controller : ControllerBase
{
    protected IActionResult Success(object data)
    {
        return Ok(new
        {
            Success = true,
            Data = data
        });
    }

    protected IActionResult Fail(string message)
    {
        return BadRequest(new
        {
            Success = false,
            Message = message
        });
    }
}

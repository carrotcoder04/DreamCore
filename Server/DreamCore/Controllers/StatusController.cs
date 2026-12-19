using DreamCore.Network;
using Microsoft.AspNetCore.Mvc;

namespace DreamCore.Controllers;

/// <summary>
/// Ví dụ REST API chạy cùng process với TCP: GET /api/status
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class StatusController : Controller
{
    [HttpGet]
    public IActionResult Get()
    {
        var server = TcpServer.Instance;
        return Success(new
        {
            Online = server?.GetClientsOnline().Length ?? 0,
            WaitingReconnect = server?.GetClientsDisconnected().Length ?? 0,
            Time = DateTime.UtcNow,
        });
    }
}

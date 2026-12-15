using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

/// <summary>The Docker health check: GET /health (the standard route) answers "Healthy" as plain text.</summary>
public class HealthController : Controller
{
    [HttpGet]
    public IActionResult Index() => Content("Healthy", "text/plain");
}

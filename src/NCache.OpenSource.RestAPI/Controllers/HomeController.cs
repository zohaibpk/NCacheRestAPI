using Microsoft.AspNetCore.Mvc;

namespace NCache.OpenSource.RestAPI.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public class HomeController : ControllerBase
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "index.html");
        return PhysicalFile(path, "text/html");
    }
}

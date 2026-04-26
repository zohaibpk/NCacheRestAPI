using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

[ApiController]
[Route("api/docs")]
[ApiExplorerSettings(IgnoreApi = true)]
public class DocsController : ControllerBase
{
    private static readonly HashSet<string> _allowed = new(StringComparer.OrdinalIgnoreCase)
        { "overview", "csharp", "java", "python", "javascript", "php", "go", "curl" };

    [HttpGet("{language}")]
    public async Task<IActionResult> Get(string language)
    {
        if (!_allowed.Contains(language))
            return NotFound();

        var path = Path.Combine(AppContext.BaseDirectory, "docs", $"{language}.md");
        if (!System.IO.File.Exists(path))
            return NotFound();

        var content = await System.IO.File.ReadAllTextAsync(path);
        return Ok(new { language, content });
    }

    [HttpGet]
    public IActionResult List() => Ok(new { languages = _allowed.OrderBy(x => x) });
}

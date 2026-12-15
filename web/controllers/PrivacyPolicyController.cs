using Microsoft.AspNetCore.Mvc;

namespace web.Controllers;

/// <summary>
/// GET /privacypolicy (the standard route): the public privacy policy that Google's OAuth consent screen requires.
/// Plain HTML (not Blazor), so it can be read without JavaScript. Intentionally not linked from the app.
/// </summary>
public class PrivacyPolicyController(IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var file = environment.WebRootFileProvider.GetFileInfo("privacypolicy.html");
        return file.Exists ? File(file.CreateReadStream(), "text/html; charset=utf-8") : NotFound();
    }
}

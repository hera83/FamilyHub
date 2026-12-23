using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using web.Repositories.GlucoseClaimFiles.Interfaces;

namespace web.Controllers;

/// <summary>
/// GET /ClaimFiles/Show/{id} (the standard route): shows a claim's file in the browser, e.g. the filled claim form as a PDF in the
/// claim's popup (step 83). Inline, never cached. The path always comes from the database (the repository), never from the address.
/// No login, like the rest of the app (deviation 2): the id is a GUID only the app knows.
/// </summary>
public class ClaimFilesController(IGlucoseClaimFileRepository fileRepository) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Show(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty || await fileRepository.GetContentAsync(id, cancellationToken) is not { } content)
        {
            return NotFound();
        }

        // Personal data: not kept by the browser or a proxy, never sniffed as something else, and only shown inside the app's own pages.
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.XFrameOptions = "SAMEORIGIN";
        Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline")
        {
            FileNameStar = content.File.OriginalFileName,
        }.ToString();
        return PhysicalFile(content.FullPath, content.File.ContentType, enableRangeProcessing: true);
    }
}

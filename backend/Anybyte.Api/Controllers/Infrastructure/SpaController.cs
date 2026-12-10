using Microsoft.AspNetCore.Mvc;

namespace Anybyte.Controllers;
// Conventional fallback route, registered after the API controllers and SignalR hub.
public sealed class SpaController(IWebHostEnvironment environment) : ControllerBase
{
    public IActionResult Index()
    {
        if (Request.Path.StartsWithSegments("/api") || Request.Path.StartsWithSegments("/media"))
            return NotFound(new { error = "Не найдено" });
        var index = Path.Combine(environment.ContentRootPath, "wwwroot", "index.html");
        if (System.IO.File.Exists(index))
            return PhysicalFile(index, "text/html");
        return new ContentResult
        {
            StatusCode = StatusCodes.Status404NotFound,
            ContentType = "text/plain",
            Content = "Frontend: npm run dev in frontend/"
        };
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FileController(IFileService fileService)
    : ControllerBase
{
    [HttpPost("upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task <IActionResult> Upload([FromForm]IFormFile file)
    {
        try
        {
            var storedFile = await fileService.Upload(file);
            
            return Ok(storedFile);

        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApi.Extensions;
using WebApi.Models;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>
/// Provides authorized HTTP endpoints for booking attachments.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FileController(IFileService fileService)
    : ControllerBase
{
    [HttpPost("{bookingType}/{bookingId:long}/upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        string bookingType,
        long bookingId,
        [FromForm] IFormFile file)
    {
        try
        {
            AttachmentBookingType type =
                bookingType.ToLowerInvariant() switch
                {
                    "stay" => AttachmentBookingType.Stay,
                    "travel" => AttachmentBookingType.Travel,

                    _ => throw new ArgumentException(
                        "Invalid booking type.")
                };

            var attachment = await fileService.Upload(
                User.GetUserId(),
                bookingId,
                type,
                file);

            return Ok(new
            {
                attachment.Id,
                attachment.BookingId,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes,
                attachment.UploadedBy,
                attachment.UploaderName,
                attachment.UploadedAt
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
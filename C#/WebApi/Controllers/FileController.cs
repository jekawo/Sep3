
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApi.Extensions;
using WebApi.Models;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>
/// Provides authorized HTTP endpoints for uploading,
/// listing and opening booking attachments.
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
            var attachment = await fileService.Upload(
                User.GetUserId(),
                bookingId,
                ParseBookingType(bookingType),
                file);

            return Ok(attachment.ToDto());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{bookingType}/{bookingId:long}")]
    public async Task<IActionResult> GetForBooking(
        string bookingType,
        long bookingId)
    {
        try
        {
            var attachments = await fileService.GetForBooking(
                User.GetUserId(),
                bookingId,
                ParseBookingType(bookingType));

            return Ok(attachments
                .Select(attachment => attachment.ToDto())
                .ToList());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{bookingType}/{bookingId:long}/{attachmentId:long}/open")]
    public async Task<IActionResult> Open(
        string bookingType,
        long bookingId,
        long attachmentId)
    {
        try
        {
            var result = await fileService.Open(
                User.GetUserId(),
                bookingId,
                ParseBookingType(bookingType),
                attachmentId);

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Cache-Control"] = "no-store";

            return File(
                result.Content,
                result.Attachment.ContentType,
                result.Attachment.FileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (FileNotFoundException)
        {
            return NotFound("The stored file could not be found.");
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound("The stored file could not be found.");
        }
    }
    
    [HttpDelete("{bookingType}/{bookingId:long}/{attachmentId:long}")]
    public async Task<IActionResult> Delete(
        string bookingType,
        long bookingId,
        long attachmentId)
    {
        try
        {
            await fileService.Delete(
                User.GetUserId(),
                bookingId,
                ParseBookingType(bookingType),
                attachmentId);

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // Converts the route parameter into a supported booking type.
    private static AttachmentBookingType ParseBookingType(
        string bookingType)
    {
        return bookingType.ToLowerInvariant() switch
        {
            "stay" => AttachmentBookingType.Stay,
            "travel" => AttachmentBookingType.Travel,

            _ => throw new ArgumentException(
                "Invalid booking type.")
        };
    }
}

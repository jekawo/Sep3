
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApi.Extensions;
using WebApi.Models;
using WebApi.Services.Interfaces;
using Tagalong.Contracts;
using WebApi.Services;
using WebApi.Gateways.Interfaces;

namespace WebApi.Controllers;

/// <summary>
/// Provides authorized HTTP endpoints for uploading,
/// listing and opening booking attachments.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FileController(
    IFileService fileService,
    ITripNotifier notifier,
    IStayBookingGateway stays,
    ITravelBookingGateway travels,
    ILogger<FileController> logger)
    : ControllerBase
{
    /// <summary>Uploads a file to a stay or travel booking. The file is encrypted before it is stored.</summary>
    [HttpPost("{bookingType}/{bookingId:long}/upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        string bookingType,
        long bookingId,
        [FromForm] IFormFile file)
    {
        try
        {
            long userId = User.GetUserId();
            var type = ParseBookingType(bookingType);

            var attachment = await fileService.Upload(
                userId,
                bookingId,
                type,
                file);

            await NotifyAttachmentsChangedAsync(
                userId, bookingId, type);

            return Ok(attachment.ToDto());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Lists the files of a booking.</summary>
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

    /// <summary>Decrypts a file and returns it. The response is never cached.</summary>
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
    
    /// <summary>Deletes a file from a booking.</summary>
    [HttpDelete("{bookingType}/{bookingId:long}/{attachmentId:long}")]
    public async Task<IActionResult> Delete(
        string bookingType,
        long bookingId,
        long attachmentId)
    {
        try
        {
            long userId = User.GetUserId();
            var type = ParseBookingType(bookingType);

            await fileService.Delete(
                userId,
                bookingId,
                type,
                attachmentId);

            await NotifyAttachmentsChangedAsync(
                userId, bookingId, type);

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
    // Notifies connected trip members after an attachment changes.
    private async Task NotifyAttachmentsChangedAsync(
        long userId,
        long bookingId,
        AttachmentBookingType bookingType)
    {
        try
        {
            long tripId = bookingType switch
            {
                AttachmentBookingType.Stay =>
                    (await stays.GetById(userId, bookingId)).TripId,

                AttachmentBookingType.Travel =>
                    (await travels.GetById(userId, bookingId)).TripId,

                _ => throw new ArgumentException("Invalid booking type.")
            };

            await notifier.Changed(
                tripId, LiveScope.Attachments);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Could not notify clients about attachment changes for booking {BookingId}.",
                bookingId);
        }
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

/// <summary>
/// Communicates with the booking attachment API
/// through authenticated HTTP requests.
/// </summary>
public class HttpFileService(
    HttpClient client,
    TokenStore tokenStore) : IFileClientService
{
    private static string FileUrl(
        string bookingType,
        long bookingId)
        => $"/api/file/{bookingType}/{bookingId}";

    /// <inheritdoc />
    public async Task<BookingAttachmentDto> UploadAsync(
        string bookingType,
        long bookingId,
        string fileName,
        string contentType,
        byte[] content)
    {
        var token = await tokenStore.GetValidAccessTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new HttpRequestException(
                "Authentication required.",
                null,
                HttpStatusCode.Unauthorized);
        }

        // Send the file as multipart form data.
        using var form = new MultipartFormDataContent();

        using var fileContent = new ByteArrayContent(content);

        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        form.Add(fileContent, "file", fileName);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{FileUrl(bookingType, bookingId)}/upload");

        request.Content = form;

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        if (!string.IsNullOrEmpty(tokenStore.LiveConnectionId))
        {
            request.Headers.Add(
                "X-Connection-Id",
                tokenStore.LiveConnectionId);
        }

        using var response = await client.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await tokenStore.ClearTokensAsync();
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<BookingAttachmentDto>()
            ?? throw new InvalidOperationException(
                "Could not upload attachment.");
    }

    /// <inheritdoc />
    public async Task<List<BookingAttachmentDto>> GetForBookingAsync(
        string bookingType,
        long bookingId)
    {
        using var response = await client.SendAuthorizedAsync(
            tokenStore,
            HttpMethod.Get,
            FileUrl(bookingType, bookingId));

        return await response.Content
            .ReadFromJsonAsync<List<BookingAttachmentDto>>()
            ?? new List<BookingAttachmentDto>();
    }

    /// <inheritdoc />
    public async Task<byte[]> OpenAsync(
        string bookingType,
        long bookingId,
        long attachmentId)
    {
        using var response = await client.SendAuthorizedAsync(
            tokenStore,
            HttpMethod.Get,
            $"{FileUrl(bookingType, bookingId)}/{attachmentId}/open");

        return await response.Content.ReadAsByteArrayAsync();
    }
    
    // Sends an authenticated request to remove an attachment.
    public async Task DeleteAsync(
        string bookingType,
        long bookingId,
        long attachmentId)
    {
        using var response = await client.SendAuthorizedAsync(
            tokenStore,
            HttpMethod.Delete,
            $"{FileUrl(bookingType, bookingId)}/{attachmentId}");
    }
}   
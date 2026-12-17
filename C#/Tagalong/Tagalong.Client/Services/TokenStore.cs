
using System.Net;
using System.Text.Json;
using Microsoft.JSInterop;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services.Interfaces;

namespace Tagalong.Client.Services;

/// <summary>Keeps the login session in the browser and renews the access token when it is about to expire.</summary>
public class TokenStore
{
    private const string StorageKey = "tagalong.session";

    private readonly IJSRuntime js;
    private readonly IAuthService authService;
    private readonly CustomAuthStateProvider authStateProvider;

    private readonly SemaphoreSlim tokenLock = new(1, 1);

    private bool initialized;

    public LoginResponse? Tokens { get; private set; }

    /// <summary>Raised when the tokens are removed: logout, or a session that could not be renewed.</summary>
    public event Action? SignedOut;

    /// <summary>
    /// The id of the SignalR connection, sent with every request so the server does not tell
    /// this client about its own writes. It lives here because every request already gets this object.
    /// </summary>
    public string? LiveConnectionId { get; set; }

    public TokenStore(
        IJSRuntime js,
        IAuthService authService,
        CustomAuthStateProvider authStateProvider)
    {
        this.js = js;
        this.authService = authService;
        this.authStateProvider = authStateProvider;
    }

    /// <summary>Loads a saved session from the browser. Safe to call more than once.</summary>
    public async Task InitializeAsync()
    {
        await tokenLock.WaitAsync();

        try
        {
            if (initialized)
                return;

            var json = await js.InvokeAsync<string?>(
                "sessionStorage.getItem", StorageKey);

            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    Tokens =
                        JsonSerializer.Deserialize<LoginResponse>(json);

                    await EnsureValidTokenAsync();
                }
                catch (JsonException)
                {
                    await ClearTokensInternalAsync();
                }
                catch (ArgumentException)
                {
                    await ClearTokensInternalAsync();
                }
            }

            initialized = true;
        }
        finally
        {
            tokenLock.Release();
        }
    }

    /// <summary>Saves the tokens after a login.</summary>
    public async Task SetTokensAsync(LoginResponse login)
    {
        await tokenLock.WaitAsync();

        try
        {
            await SaveTokensAsync(login);
        }
        finally
        {
            tokenLock.Release();
        }
    }

    /// <summary>
    /// Returns an access token that is still valid, refreshing it first if needed. Null when logged out.
    /// </summary>
    public async Task<string?> GetValidAccessTokenAsync()
    {
        await tokenLock.WaitAsync();

        try
        {
            return await EnsureValidTokenAsync();
        }
        finally
        {
            tokenLock.Release();
        }
    }

    private async Task<string?> EnsureValidTokenAsync()
    {
        if (Tokens is null)
            return null;

        if (Tokens.Expiry > DateTime.UtcNow.AddSeconds(30) &&
            !string.IsNullOrWhiteSpace(Tokens.Token))
        {
            authStateProvider.SetAuthenticatedUser(
                JwtHelper.GetClaims(Tokens.Token));

            return Tokens.Token;
        }

        if (Tokens.RefreshTokenExpiry <= DateTime.UtcNow ||
            string.IsNullOrWhiteSpace(Tokens.RefreshToken))
        {
            await ClearTokensInternalAsync();
            return null;
        }

        try
        {
            var refreshed = await authService.RefreshAsync(
                Tokens.RefreshToken);

            await SaveTokensAsync(refreshed);

            return refreshed.Token;
        }
        catch (HttpRequestException e)
            when (e.StatusCode == HttpStatusCode.Unauthorized)
        {
            await ClearTokensInternalAsync();
            return null;
        }
        catch
        {
            await ClearTokensInternalAsync();
            throw;
        }
    }

    private async Task SaveTokensAsync(LoginResponse login)
    {
        var claims = JwtHelper.GetClaims(login.Token).ToList();

        // Shown to the user once, and never kept in the browser.
        login.RecoveryCode = null;

        var json = JsonSerializer.Serialize(login);

        await js.InvokeVoidAsync(
            "sessionStorage.setItem", StorageKey, json);

        Tokens = login;

        authStateProvider.SetAuthenticatedUser(claims);
    }

    /// <summary>Removes the session from the browser.</summary>
    public async Task ClearTokensAsync()
    {
        await tokenLock.WaitAsync();

        try
        {
            await ClearTokensInternalAsync();
        }
        finally
        {
            tokenLock.Release();
        }
    }

    private async Task ClearTokensInternalAsync()
    {
        Tokens = null;

        authStateProvider.SetAnonymousUser();

        SignedOut?.Invoke();

        await js.InvokeVoidAsync(
            "sessionStorage.removeItem", StorageKey);
    }

    /// <summary>Ends the session on the server and removes it here.</summary>
    public async Task LogoutAsync()
    {
        await tokenLock.WaitAsync();

        try
        {
            if (!string.IsNullOrWhiteSpace(Tokens?.RefreshToken))
            {
                await authService.LogoutAsync(
                    Tokens.RefreshToken);
            }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            // The server could not be reached. This device is logged out either way.
        }
        finally
        {
            try
            {
                await ClearTokensInternalAsync();
            }
            finally
            {
                tokenLock.Release();
            }
        }
    }
}

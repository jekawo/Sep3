using Tagalong.Client.Models;

namespace Tagalong.Client.Services;

public class TokenStore
{
    public LoginResponse? Tokens { get; private set; }
    
    public bool IsLoggedIn => Tokens is not null;

    public event Action? OnChange;
    
    public void SetTokens(LoginResponse login)
    {
        Tokens = login;
        OnChange?.Invoke();
    }

    public void ClearTokens()
    {
        Tokens = null;
        OnChange?.Invoke();
    }
}
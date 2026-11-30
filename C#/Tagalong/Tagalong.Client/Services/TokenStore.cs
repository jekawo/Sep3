using Tagalong.Client.Models;

namespace Tagalong.Client.Services;

public class TokenStore
{
    public LoginResponse? Tokens { get; private set; }

    public void SetTokens(LoginResponse login)
    {
        Tokens = login;
    }

    public void ClearTokens()
    {
        Tokens = null;
    }
}
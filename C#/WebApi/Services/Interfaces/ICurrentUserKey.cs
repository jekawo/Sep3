namespace WebApi.Services.Interfaces;

/// <summary>The private key of the user making the current request.</summary>
public interface ICurrentUserKey
{
    byte[] PrivateKey { get; }
}

namespace Tagalong.Contracts.Response;

/// <param name="RecoveryCode">Shown once. It is the only way back in after a forgotten password.</param>
public record RecoveryCodeResponse(string RecoveryCode);

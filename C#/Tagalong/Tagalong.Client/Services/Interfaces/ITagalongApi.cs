namespace Tagalong.Client.Services.Interfaces;

/// <summary>The demo activity endpoint.</summary>
public interface ITagalongApi
{
    /// <summary>Posts a demo activity.</summary>
    public Task SendActivity(string activity);
}
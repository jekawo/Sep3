using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Tagalong.Client.Services;

namespace Tagalong.Client;

/// <summary>Entry point of the WebAssembly client.</summary>
internal class Program
{
    static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);

        // Locally the WebApi is on its own port (the default). Deployed, the WebApi is behind the same
        // address as this app (a proxy routes /api and /hub), so the page's own address is used.
        // WebApi:BaseUrl overrides both.
        var apiBase = builder.Configuration["WebApi:BaseUrl"] is { Length: > 0 } configured
            ? new Uri(configured)
            : builder.HostEnvironment.IsDevelopment() ? null : new Uri(builder.HostEnvironment.BaseAddress);

        if (apiBase is not null)
        {
            builder.Configuration["WebApi:HubUrl"] ??= new Uri(apiBase, "hub").ToString();
        }

        builder.Services.AddTagalongClientServices(apiBase);

        await builder.Build().RunAsync();
    }
}

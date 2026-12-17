using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Hosting;

namespace Tagalong.Client.Components.Pages.Dev;

/// <summary>Development page that shows the shared components with example data.</summary>
public partial class ComponentGallery : ComponentBase
{
    public ComponentGallery(IServiceProvider services)
    {
        Services = services;
    }

    private readonly IServiceProvider Services;

    private bool isDevelopment;

    protected override void OnInitialized()
    {
        // In the browser (WebAssembly) the environment is IWebAssemblyHostEnvironment.
        // During server prerendering only IHostEnvironment exists, so check both.
        isDevelopment = Services.GetService<IWebAssemblyHostEnvironment>()?.IsDevelopment()
                        ?? Services.GetService<IHostEnvironment>()?.IsDevelopment()
                        ?? false;
    }
}

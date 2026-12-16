using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Hosting;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages.Dev;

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

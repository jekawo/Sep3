using Tagalong.Client.Services;
using Tagalong.Components;

namespace Tagalong;

/// <summary>Entry point of the server that hosts the Blazor app.</summary>
public class Program
{
    /// <summary>Registers the services and runs the web server.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddInteractiveWebAssemblyComponents();

        // The WebApi's address, for the components that run on the server. Unset means the local
        // development address. In a container it is the WebApi's internal address (WebApi__BaseUrl).
        var apiBase = builder.Configuration["WebApi:BaseUrl"] is { Length: > 0 } configured
            ? new Uri(configured)
            : null;

        if (apiBase is not null)
        {
            builder.Configuration["WebApi:HubUrl"] ??= new Uri(apiBase, "hub").ToString();
        }

        builder.Services.AddTagalongClientServices(apiBase);

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseWebAssemblyDebugging();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();

        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(typeof(Tagalong.Client.Components._Imports).Assembly);

        app.Run();
    }
}

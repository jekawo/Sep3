using Tagalong.Client.Services.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;

namespace Tagalong.Client.Services;

/// <summary>Registers the client's services, used by both the browser and the server host.</summary>
public static class ServiceCollectionExtensions
{
    private static readonly Uri DefaultApiBaseAddress =
        new Uri("https://localhost:7092");

    // Registers the client services. Call from both the WebAssembly and the server host.
    // apiBaseAddress is where the WebApi is; it defaults to the local development address.
    public static IServiceCollection AddTagalongClientServices(
        this IServiceCollection services, Uri? apiBaseAddress = null)
    {
        var baseAddress = apiBaseAddress ?? DefaultApiBaseAddress;

        services.AddAuthorizationCore();
        
        services.AddHttpClient<ITagalongApi, TagalongHttpClient>(client =>
            client.BaseAddress = baseAddress);
        
        services.AddHttpClient<IActivityService, HttpActivityService>(client =>
            client.BaseAddress = baseAddress);
        
        services.AddHttpClient<IExpenseService, HttpExpenseService>(client =>
            client.BaseAddress = baseAddress);
        
        // Pages use ITripService, which keeps the trip list for a short time (CachedTripService)
        // and calls the API through HttpTripService.
        services.AddHttpClient<HttpTripService>(client =>
            client.BaseAddress = baseAddress);
        services.AddScoped<ITripService, CachedTripService>();
        
        services.AddHttpClient<IInviteService, HttpInviteService>(client =>
            client.BaseAddress = baseAddress);

        services.AddHttpClient<INotificationService, HttpNotificationService>(client =>
            client.BaseAddress = baseAddress);

        services.AddHttpClient<IBudgetService, HttpBudgetService>(client =>
            client.BaseAddress = baseAddress);

        services.AddHttpClient<IAuthService, HttpAuthService>(client =>
            client.BaseAddress = baseAddress);

        services.AddHttpClient<IEmergencyContactService, HttpEmergencyContactService>(client =>
            client.BaseAddress = baseAddress);

        services.AddHttpClient<IAccountService, HttpAccountService>(client =>
            client.BaseAddress = baseAddress);
        
        services.AddHttpClient<ITravelBookingService, HttpTravelBookingService>(client =>
            client.BaseAddress = baseAddress);
        
        services.AddHttpClient<IStayBookingService, HttpStayBookingService>(client =>
            client.BaseAddress = baseAddress);
        
        services.AddHttpClient<IFileClientService, HttpFileService>(client =>
            client.BaseAddress = baseAddress);

        services.AddScoped<SelectedTripState>();
        services.AddScoped<ApiCache>();
        services.AddScoped<LiveUpdateService>();
        services.AddScoped<NotificationState>();
        services.AddScoped<CurrentUser>();
        
        services.AddScoped<TokenStore>();
        
        services.AddScoped<CustomAuthStateProvider>();

        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<CustomAuthStateProvider>());
        
        return services;
    }
}
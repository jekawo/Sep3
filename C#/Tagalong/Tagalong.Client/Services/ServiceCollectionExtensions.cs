using Tagalong.Client.Services.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;

namespace Tagalong.Client.Services;

public static class ServiceCollectionExtensions
{
    private static readonly Uri ApiBaseAddress =
        new Uri("https://localhost:7092");

    // Registers the client services. Call from both the WebAssembly and the server host,
    
    public static IServiceCollection AddTagalongClientServices(
        this IServiceCollection services)
    {
        services.AddAuthorizationCore();
        
        services.AddHttpClient<ITagalongApi, TagalongHttpClient>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        services.AddHttpClient<IActivityService, HttpActivityService>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        services.AddHttpClient<IExpenseService, HttpExpenseService>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        // Pages use ITripService, which keeps the trip list for a short time (CachedTripService)
        // and calls the API through HttpTripService.
        services.AddHttpClient<HttpTripService>(client =>
            client.BaseAddress = ApiBaseAddress);
        services.AddScoped<ITripService, CachedTripService>();
        
        services.AddHttpClient<IInviteService, HttpInviteService>(client =>
            client.BaseAddress = ApiBaseAddress);

        services.AddHttpClient<IBudgetService, HttpBudgetService>(client =>
            client.BaseAddress = ApiBaseAddress);

        services.AddHttpClient<IAuthService, HttpAuthService>(client =>
            client.BaseAddress = ApiBaseAddress);

        services.AddHttpClient<IEmergencyContactService, HttpEmergencyContactService>(client =>
            client.BaseAddress = ApiBaseAddress);

        services.AddHttpClient<IAccountService, HttpAccountService>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        services.AddHttpClient<ITravelBookingService, HttpTravelBookingService>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        services.AddHttpClient<IStayBookingService, HttpStayBookingService>(client =>
            client.BaseAddress = ApiBaseAddress);
        
        services.AddHttpClient<IFileClientService, HttpFileService>(client =>
            client.BaseAddress = ApiBaseAddress);

        services.AddScoped<SelectedTripState>();
        services.AddScoped<ApiCache>();
        services.AddScoped<LiveUpdateService>();
        services.AddScoped<CurrentUser>();
        
        services.AddScoped<TokenStore>();
        
        services.AddScoped<CustomAuthStateProvider>();

        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<CustomAuthStateProvider>());
        
        return services;
    }
}
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using WebApi.Helpers;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WebApi.Extensions;
using WebApi.Gateways;
using WebApi.Gateways.Interfaces;
using WebApi.Infrastructure;
using WebApi.Services;
using WebApi.Services.Interfaces;
using Proto = Tagalong.Grpc;

namespace WebApi;

/// <summary>Composition root of the WebApi.</summary>
public class Program
{
    /// <summary>Registers the services and the request pipeline, then runs the server.</summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.

        // The Validate extensions report missing fields, so the implicit [Required] check is turned off.
        builder.Services.AddControllers(options =>
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<NotImplementedExceptionHandler>();
        builder.Services.AddExceptionHandler<RpcExceptionHandler>();

        builder.Services.AddSignalR();

        // The Blazor client runs on a different origin, so SignalR needs CORS with credentials.
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy => policy
                .WithOrigins("https://localhost:7192", "http://localhost:5103")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
        });

        // The Java data server. Each gRPC service gets its own generated client.
        // Overridable (DataServer__Address) so the container setup can point at the data server's service name.
        var dataServer = new Uri(builder.Configuration["DataServer:Address"] ?? "http://localhost:5001");

        builder.Services.AddGrpcClient<Proto.UserService.UserServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.RefreshTokenService.RefreshTokenServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.TripService.TripServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.ActivityService.ActivityServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.VoteService.VoteServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.InviteService.InviteServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.BudgetService.BudgetServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.ExpenseService.ExpenseServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.TravelBookingService.TravelBookingServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.EmergencyContactService.EmergencyContactServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.StayBookingService.StayBookingServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.BookingAttachmentService.BookingAttachmentServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<Proto.KeyService.KeyServiceClient>(o => o.Address = dataServer);
        
        // Services only know the gateway interfaces, so changing the registration here swaps the
        // data source without touching them. If one interface is registered twice, the last one wins.
        // Scoped means one instance per HTTP request.
        builder.Services.AddScoped<IUserGateway, GrpcUserGateway>();
        builder.Services.AddScoped<IRefreshTokenGateway, GrpcRefreshTokenGateway>();
        builder.Services.AddScoped<ITripGateway, GrpcTripGateway>();
        builder.Services.AddScoped<IActivityGateway, GrpcActivityGateway>();
        builder.Services.AddScoped<IVoteGateway, GrpcVoteGateway>();
        builder.Services.AddScoped<IInviteGateway, GrpcInviteGateway>();
        builder.Services.AddScoped<IBudgetGateway, GrpcBudgetGateway>();
        builder.Services.AddScoped<IExpenseGateway, GrpcExpenseGateway>();
        builder.Services.AddScoped<ITravelBookingGateway, GrpcTravelBookingGateway>();
        builder.Services.AddScoped<IEmergencyContactGateway, GrpcEmergencyContactGateway>();
        builder.Services.AddScoped<IStayBookingGateway, GrpcStayBookingGateway>();
        builder.Services.AddScoped<IFileGateway, GrpcFileGateway>();
        builder.Services.AddScoped<IKeyGateway, GrpcKeyGateway>();

        // Read at startup, so a missing or malformed key stops the server instead of failing later.
        var serverKey = ServerKey.From(builder.Configuration);
        builder.Services.AddSingleton(serverKey);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUserKey, CurrentUserKey>();
        builder.Services.AddScoped<IAccountKeyService, AccountKeyService>();
        builder.Services.AddScoped<ITripKeyService, TripKeyService>();

        // A recovery code is far too long to guess; this also keeps the endpoint from being hammered.
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Constants.RecoveryRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
        });

        builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ITripService, TripService>();
        builder.Services.AddScoped<IActivityService, ActivityService>();
        builder.Services.AddScoped<IInviteService, InviteService>();
        builder.Services.AddScoped<IBudgetService, BudgetService>();
        builder.Services.AddScoped<IExpenseService, ExpenseService>();
        builder.Services.AddScoped<IFileService, FileService>();
        builder.Services.AddScoped<IStayBookingService, StayBookingService>();
        builder.Services.AddScoped<ITravelBookingService, TravelBookingService>();
        
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<LiveConnections>();
        builder.Services.AddSingleton<ITripNotifier, TripNotifier>();
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<RevokedSessions>();

        builder.Services.AddGrpcClient<Proto.EmergencyContactService.EmergencyContactServiceClient>(o => o.Address = dataServer);
        builder.Services.AddScoped<IEmergencyContactGateway, GrpcEmergencyContactGateway>();
        builder.Services.AddScoped<IEmergencyContactService, EmergencyContactService>();

        builder.Services.AddGrpcClient<Proto.NotificationService.NotificationServiceClient>(o => o.Address = dataServer);
        builder.Services.AddScoped<INotificationGateway, GrpcNotificationGateway>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        

        var jwtKey = builder.Configuration[Constants.JwtKey]
                     ?? throw new InvalidOperationException($"Missing configuration value {Constants.JwtKey}.");

        // How incoming "Authorization: Bearer <token>" headers are checked. The issuer, audience and
        // key must match the ones AuthenticationService uses to create the token.
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    // The default is 5 minutes, which is a lot for a short-lived token.
                    ClockSkew = Constants.ClockSkew,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration[Constants.JwtIssuer],
                    ValidAudience = builder.Configuration[Constants.JwtAudience],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                };

                // Browsers cannot set the Authorization header on WebSocket connections, so SignalR
                // clients send the token as the "access_token" query parameter instead. It is only
                // accepted for the hub, because URLs are more likely than headers to end up in logs.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        if (!string.IsNullOrEmpty(accessToken) &&
                            context.HttpContext.Request.Path.StartsWithSegments(Constants.HubPath))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    },

                    // The signature and expiry are valid, but the user may have logged out since, and
                    // without a readable key the user cannot open files, so they have to log in again.
                    OnTokenValidated = context =>
                    {
                        if (context.Principal is null || KeyClaim.Read(serverKey, context.Principal) is null)
                        {
                            context.Fail("The token has no user key. Log in again.");
                            return Task.CompletedTask;
                        }

                        var revokedSessions = context.HttpContext.RequestServices.GetRequiredService<RevokedSessions>();

                        if (context.SecurityToken is not JsonWebToken token ||
                            revokedSessions.IsRevoked(context.Principal!.GetUserId(), token.IssuedAt))
                        {
                            context.Fail("The session has ended.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        // Requests pass through the middleware in this order. The exception handler is early
        // so it can catch exceptions thrown by everything after it.
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        app.UseCors();

        // Authentication finds out who the caller is, authorization decides what they may do.
        // The order matters, because [Authorize] needs to know the user first.
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        // The token is only checked when connecting, so a connection is not cut every time the
        // short-lived access token expires. Every hub method that touches a trip still checks that the
        // caller is a member, and the client stops the connection when the user logs out.
        app.MapHub<LiveHub>(Constants.HubPath);

        app.MapControllers();

        app.Run();
    }
}

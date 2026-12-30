using AddisEats.Api.Options;
using AddisEats.Api.Services;
using AddisEats.Api.Data;
using AddisEats.Api.Errors;
using AddisEats.Api.Filters;
using AddisEats.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AddisEats.Api.Auth;
using AddisEats.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using AddisEats.Api.Storage;
using AddisEats.Api.Events;
using AddisEats.Api.Notifications;
using AddisEats.Api.Hubs;
using AddisEats.Api.Ai;
using AddisEats.Api.Jobs;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider((_, options) =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.Configure<HostOptions>(options =>
    options.ShutdownTimeout = TimeSpan.FromSeconds(30));

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 2 * 1024 * 1024;
});

// MINI-PROJECT: menu API
builder.Services
    .AddOptions<MenuOptions>()
    .Bind(builder.Configuration.GetSection(MenuOptions.SectionName))
    .Validate(options => options.DefaultPageSize is >= 1 and <= 100,
        "Menu:DefaultPageSize must be between 1 and 100.")
    .ValidateOnStart();
builder.Services.AddSingleton<MenuStore>();
builder.Services.AddScoped<IMenuService, MenuService>();
// EXERCISE 1

// DAY 59: show the correlation id (a log scope) on console log lines
builder.Logging.AddSimpleConsole(o => { o.IncludeScopes = true; o.SingleLine = true; });

builder.Services.AddControllers(o => o.Filters.Add<AuditActionFilter>()).AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// DAY 57: framework 400s use the same ProblemDetails shape (plus a "code") as our own errors
builder.Services.Configure<ApiBehaviorOptions>(o =>
    o.InvalidModelStateResponseFactory = ctx =>
    {
        string requestPath = ctx.HttpContext.Request.Path.Value ?? "";
        bool isPhotoUpload = requestPath.EndsWith("/photo", StringComparison.OrdinalIgnoreCase)
            || requestPath.EndsWith("/confirmation-photo", StringComparison.OrdinalIgnoreCase);
        bool requestBodyTooLarge = isPhotoUpload
            && ctx.ModelState.Values
                .SelectMany(value => value.Errors)
                .Any(error =>
                {
                    string errorDetail = error.Exception?.ToString() ?? error.ErrorMessage;
                    return errorDetail.Contains("Request body too large", StringComparison.OrdinalIgnoreCase);
                });
        if (requestBodyTooLarge)
        {
            return ApiProblems.Create(
                StatusCodes.Status413PayloadTooLarge,
                ErrorCodes.FileTooLarge,
                "Payload Too Large",
                "Maximum file size is 5 MB.",
                ctx.HttpContext);
        }

        // Field names only: the rejected values may be personal data.
        ctx.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("AddisEats.Api.Validation")
            .LogInformation("Validation rejected {Fields}", string.Join(",",
                ctx.ModelState.Where(e => e.Value!.Errors.Count > 0).Select(e => e.Key)));
        return ApiProblems.Validation(ctx.ModelState, ctx.HttpContext);
    });

// DAY 58: responses with no body (a failed route constraint, a wrong verb) also get ProblemDetails,
// carrying the same "code" and "traceId" as every other error.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    var pd = ctx.ProblemDetails;
    pd.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;   // overwrite the framework's own id
    pd.Extensions.TryAdd("code", pd.Status switch
    {
        404 => ErrorCodes.RouteNotFound,
        405 => "METHOD_NOT_ALLOWED",
        415 => "UNSUPPORTED_MEDIA_TYPE",
        _ => "HTTP_ERROR"
    });
});
builder.Services.AddEndpointsApiExplorer();
// DAY 60: SWAGGER-BEGIN
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API",
        Version = "v1",
        Description = "Ordering and delivery for restaurants in Addis Ababa.\n\n" +
                      "Errors are ProblemDetails. Switch on the `code` field, not on the message."
    });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter the access token returned by /api/v1/auth/login."
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
    var xml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xml));
});
// DAY 60: SWAGGER-END

// EXERCISE 3 (real clock). Comment out while you run Exercise 4, restore afterwards.
// builder.Services.AddSingleton<IClock, RealClock>();

// EXERCISE 4: leave exactly ONE of these three active
builder.Services.AddSingleton<IClock, RealClock>();
// builder.Services.AddScoped<IClock, CapturedClock>();
// builder.Services.AddSingleton<IClock, CapturedClock>();
builder.Services.AddScoped<LifetimeProbe>();

// EXERCISE 5: change ONLY this line to switch provider
builder.Services.AddScoped<IPaymentProvider, TeleBirrProvider>();
// builder.Services.AddScoped<IPaymentProvider, CbeBirrProvider>();

// EXERCISE 6
builder.Services
    .AddOptions<DeliveryOptions>()
    .Bind(builder.Configuration.GetSection(DeliveryOptions.SectionName))
    .Validate(options => options.FreeAboveEtb >= 0,
        "Delivery:FreeAboveEtb must be zero or greater.")
    .Validate(options => options.DefaultFeeEtb >= 0,
        "Delivery:DefaultFeeEtb must be zero or greater.")
    .ValidateOnStart();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("orders", context =>
    {
        var subject = context.User.FindFirst("sub")?.Value;
        var partition = !string.IsNullOrEmpty(subject)
            ? $"user:{subject}"
            : $"ip:{context.Connection.RemoteIpAddress}";
        return RateLimitPartition.GetFixedWindowLimiter(
            partition,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.OnRejected = (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    };
});

// EXERCISE 7
builder.Services.AddScoped<IReceiptFormatter, ReceiptFormatter>();

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer),
        "Jwt:Issuer is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
        "Jwt:Audience is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey),
        "Jwt:SigningKey is required.")
    .Validate(options => options.SigningKey.Length >= 32,
        "Jwt:SigningKey must be at least 32 characters.")
    .Validate(options => options.AccessTokenMinutes > 0,
        "Jwt:AccessTokenMinutes must be greater than zero.")
    .Validate(options => options.RefreshTokenDays > 0,
        "Jwt:RefreshTokenDays must be greater than zero.")
    .ValidateOnStart();
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration is required.");

builder.Services.AddSingleton<AuthStore>();
builder.Services.AddSingleton<TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token)
                    && context.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            }
        };
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("VerifiedRestaurant", p => p
        .RequireRole("Restaurant")
        .RequireClaim("verified", "true"));

    o.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationHandler, OrderReadHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderCancelHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderUpdateHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, RestaurantMenuHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderComplaintHandler>();

// DAY 55
builder.Services.AddSingleton<InMemoryDb>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IRestaurantMenuService, RestaurantMenuService>();
// CORS origins are environment-specific and come from configuration.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins(allowedOrigins)
          .AllowCredentials()
          .WithMethods("GET", "POST", "PATCH", "DELETE", "PUT")
          .WithHeaders("Authorization", "Content-Type", "X-SignalR-User-Agent")));
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<OrderStatusHubNotifier>();
builder.Services
    .AddOptions<AiOptions>()
    .Bind(builder.Configuration.GetSection(AiOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
        "Ai:BaseUrl must be an absolute HTTP or HTTPS URL.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Model),
        "Ai:Model is required.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.ApiKey),
        "Ai:ApiKey is required when Ai:Enabled is true.")
    .ValidateOnStart();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<HostedAiClient>((services, client) =>
{
    AiOptions options = services.GetRequiredService<IOptionsMonitor<AiOptions>>().CurrentValue;
    client.Timeout = TimeSpan.FromSeconds(10);
    if (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out Uri? baseAddress))
        client.BaseAddress = baseAddress;
    if (!string.IsNullOrWhiteSpace(options.ApiKey))
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
});
builder.Services.AddSingleton<DisabledAiClient>();
builder.Services.AddTransient<IAiClient>(services =>
    services.GetRequiredService<IOptionsMonitor<AiOptions>>().CurrentValue.Enabled
        ? services.GetRequiredService<HostedAiClient>()
        : services.GetRequiredService<DisabledAiClient>());
builder.Services.AddSingleton<ComplaintStore>();
builder.Services.AddSingleton<ComplaintRedactor>();
builder.Services.AddScoped<ComplaintClassifier>();
builder.Services.AddScoped<ComplaintClassificationHandler>();
builder.Services.AddSingleton<ConcurrentRequestCounter>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IPhotoService, PhotoService>();
builder.Services.AddSingleton<OrderEventBus>();
builder.Services.AddSingleton<IOrderEventBus>(sp => sp.GetRequiredService<OrderEventBus>());
builder.Services.AddScoped<IEmailSender, FileEmailSender>();
builder.Services.AddScoped<IEmailTemplateRenderer, TemplateEmailRenderer>();
builder.Services.AddScoped<INotificationChannel, EmailChannel>();
builder.Services.AddScoped<INotificationChannel, SmsChannel>();
builder.Services.AddSingleton<NotificationDeadLetterStore>();
builder.Services.AddSingleton<NotificationPreferenceStore>();
builder.Services.AddSingleton<NotificationDispatcher>();
builder.Services.AddScoped<OrderNotificationEventHandler>();
builder.Services.AddScoped<OrphanedFileSweepHandler>();
builder.Services.AddScoped<RestaurantDailyDigestHandler>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHostedService<OrphanedFileSweeper>();
builder.Services.AddHostedService<RestaurantDailyDigestScheduler>();
var app = builder.Build();

// DAY 59: the pipeline. Order is behaviour; the reason for each line is in README.md.
app.UseMiddleware<ExceptionHandlingMiddleware>();   // outermost
app.UseMiddleware<CorrelationIdMiddleware>();       // id before any logging
app.UseMiddleware<RequestTimingMiddleware>();       // measures everything below
app.UseStatusCodePages();                           // body for empty 404/405/415
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
// /admin is its own branch: it never reaches routing or the controllers.
app.Map("/admin", admin =>
{
    admin.UseMiddleware<ApiKeyMiddleware>();
    admin.Run(ctx => ctx.Response.WriteAsJsonAsync(new { message = "Admin area." }));
});

app.UseRouting();
app.UseAuthentication();                            // authenticate before user-partitioned rate limits
app.UseCors("frontend");                            // CORS runs after authentication metadata is available
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");
app.MapFallback(async context =>
{
    context.Response.StatusCode = StatusCodes.Status404NotFound;
    await context.Response.WriteAsJsonAsync(new
    {
        type = "https://addiseats.et/errors/route-not-found",
        title = "Route not found.",
        status = 404,
        detail = "No route matches this request.",
        instance = context.Request.Path.Value,
        code = ErrorCodes.RouteNotFound,
        traceId = context.TraceIdentifier
    });
}).AllowAnonymous();

app.Run();

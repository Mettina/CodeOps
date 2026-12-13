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

var builder = WebApplication.CreateBuilder(args);

// MINI-PROJECT: menu API
builder.Services.Configure<MenuOptions>(builder.Configuration.GetSection(MenuOptions.SectionName));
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
    var xml = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xml));
});
// DAY 60: SWAGGER-END

// EXERCISE 3 (real clock). Comment out while you run Exercise 4, restore afterwards.
// builder.Services.AddSingleton<IClock, RealClock>();

// EXERCISE 4: leave exactly ONE of these three active
builder.Services.AddTransient<IClock, CapturedClock>();
// builder.Services.AddScoped<IClock, CapturedClock>();
// builder.Services.AddSingleton<IClock, CapturedClock>();
builder.Services.AddScoped<LifetimeProbe>();

// EXERCISE 5: change ONLY this line to switch provider
builder.Services.AddScoped<IPaymentProvider, TeleBirrProvider>();
// builder.Services.AddScoped<IPaymentProvider, CbeBirrProvider>();

// EXERCISE 6
builder.Services.Configure<DeliveryOptions>(builder.Configuration.GetSection(DeliveryOptions.SectionName));

// EXERCISE 7
builder.Services.AddScoped<IReceiptFormatter, ReceiptFormatter>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration is required.");

builder.Services.AddSingleton<AuthStore>();
builder.Services.AddSingleton<TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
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

// DAY 55
builder.Services.AddSingleton<InMemoryDb>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IRestaurantMenuService, RestaurantMenuService>();
// DAY 55: CORS 
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
          .AllowAnyHeader()
          .AllowAnyMethod()));
builder.Services.AddSingleton<OrderStore>();
builder.Services.AddScoped<IOrderService, OrderService>();
var app = builder.Build();

// DAY 59: the pipeline. Order is behaviour; the reason for each line is in README.md.
app.UseMiddleware<ExceptionHandlingMiddleware>();   // outermost
app.UseMiddleware<CorrelationIdMiddleware>();       // id before any logging
app.UseMiddleware<RequestTimingMiddleware>();       // measures everything below
app.UseStatusCodePages();                           // body for empty 404/405/415

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("frontend");

// /admin is its own branch: it never reaches routing or the controllers.
app.Map("/admin", admin =>
{
    admin.UseMiddleware<ApiKeyMiddleware>();
    admin.Run(ctx => ctx.Response.WriteAsJsonAsync(new { message = "Admin area." }));
});

app.UseRouting();
// app.UseRateLimiter();                            // Day 63
app.UseAuthentication();                            // already in use by /api/v1/lab/secret
app.UseAuthorization();
app.MapControllers();

app.Run();

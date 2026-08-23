using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services;
using WhatsAppAIBusiness.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is missing in configuration.");
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", policy => policy.RequireRole("SuperAdmin"));
    options.AddPolicy("TenantOnly", policy => policy.RequireRole("Tenant"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WhatsApp AI Business Assistant Platform API",
        Version = "v1",
        Description = "Backend MVP for multi-tenant AI business chatbot knowledge and test chat APIs."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a valid JWT bearer token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<JwtHelper>();
builder.Services.AddScoped<CurrentUserHelper>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IBusinessKnowledgeService, BusinessKnowledgeService>();
builder.Services.AddScoped<ITenantAnswerDraftService, TenantAnswerDraftService>();
builder.Services.AddScoped<IBookingHandoffService, BookingHandoffService>();
builder.Services.AddScoped<IActionHandoffService, ActionHandoffService>();
builder.Services.AddScoped<IMenuOptionService, MenuOptionService>();
builder.Services.AddScoped<IWhatsAppSettingsService, WhatsAppSettingsService>();
builder.Services.AddScoped<IAIBusinessReplyService, AIBusinessReplyService>();
builder.Services.AddScoped<IWhatsAppMessageProcessorService, WhatsAppMessageProcessorService>();
builder.Services.AddHttpClient<IGeminiAIService, GeminiAIService>();
builder.Services.AddHttpClient<IWhatsAppCloudService, WhatsAppCloudService>();
builder.Services.AddScoped<IDatabaseSchemaInitializer, DatabaseSchemaInitializer>();

var app = builder.Build();

var geminiApiKey = app.Configuration["Gemini:ApiKey"];
var geminiModel = app.Configuration["Gemini:Model"];

var isGeminiApiKeyConfigured = !string.IsNullOrWhiteSpace(geminiApiKey);

app.Logger.LogInformation("Gemini API Key configured: {IsConfigured}", isGeminiApiKeyConfigured);
app.Logger.LogInformation("Gemini Model: {GeminiModel}", geminiModel);

using (var scope = app.Services.CreateScope())
{
    var schemaInitializer = scope.ServiceProvider.GetRequiredService<IDatabaseSchemaInitializer>();
    await schemaInitializer.InitializeAsync();
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    if (httpContext.Response.HasStarted)
    {
        return;
    }

    if (httpContext.Response.StatusCode == StatusCodes.Status401Unauthorized)
    {
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsync("{\"message\":\"Authentication required. Please login and send a valid Bearer token.\"}");
    }
    else if (httpContext.Response.StatusCode == StatusCodes.Status403Forbidden)
    {
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsync("{\"message\":\"Access denied. This endpoint requires a different role. Tenant management endpoints under /api/Tenants require SuperAdmin login.\"}");
    }
});

app.UseCors("FrontendCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/api/debug/config", (IConfiguration config, IWebHostEnvironment env) =>
{
    var apiKey = config["Gemini:ApiKey"];
    var model = config["Gemini:Model"];

    return Results.Ok(new
    {
        environment = env.EnvironmentName,
        contentRootPath = env.ContentRootPath,
        hasGeminiApiKey = !string.IsNullOrWhiteSpace(apiKey),
        geminiApiKeyLength = string.IsNullOrWhiteSpace(apiKey) ? 0 : apiKey.Length,
        geminiModel = model
    });
});

app.MapControllers();
app.Run();










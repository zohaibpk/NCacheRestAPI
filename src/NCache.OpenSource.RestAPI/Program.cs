using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using NCache.OpenSource.RestAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// ── MVC + Controllers ─────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── Singleton services ────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionPool, ConnectionPool>();
builder.Services.AddSingleton<IJwtService, JwtService>();

// ── JWT Authentication ────────────────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret must be configured in appsettings.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer           = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidateAudience         = true,
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            ValidateLifetime         = true,
            ClockSkew                = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "NCache OpenSource REST API",
        Version     = "v1",
        Description = "A REST API wrapper for the Alachisoft NCache OpenSource SDK.\n\n" +
                      "**Authentication**: Call `POST /api/auth/connect` to obtain a JWT bearer token, " +
                      "then include it as `Authorization: Bearer <token>` on all subsequent requests.\n\n" +
                      "**Supported operations**: CRUD, Bulk operations, Expiry (Absolute/Sliding), Administration.\n\n" +
                      "**Author**: [zohaibpk](https://github.com/zohaibpk)  |  " +
                      "[GitHub](https://github.com/zohaibpk/ncache-rest-api)",
        Contact = new OpenApiContact { Name = "zohaibpk", Url = new Uri("https://github.com/zohaibpk") },
        License = new OpenApiLicense { Name = "MIT" }
    });

    c.EnableAnnotations();

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter: **Bearer &lt;token&gt;** — obtain your token from `POST /api/auth/connect`."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);
});

// ── Build ─────────────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NCache OpenSource REST API v1");
    c.DocumentTitle = "NCache OpenSource REST API";
    c.RoutePrefix   = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

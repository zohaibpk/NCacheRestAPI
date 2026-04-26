using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace NCache.OpenSource.RestAPI.Services;

public sealed class JwtService : IJwtService
{
    private readonly IConfiguration _config;
    private readonly JwtSecurityTokenHandler _handler = new();

    public JwtService(IConfiguration config) => _config = config;

    public string GenerateToken(string connectionId, string cacheName, string serverAddress, int serverPort, int expiryHours)
    {
        var key = GetSigningKey();
        var claims = new[]
        {
            new Claim("connectionId", connectionId),
            new Claim("cacheName",    cacheName),
            new Claim("serverAddress", serverAddress),
            new Claim("serverPort",   serverPort.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer:   _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims:   claims,
            expires:  DateTime.UtcNow.AddHours(expiryHours),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return _handler.WriteToken(token);
    }

    public bool TryValidateToken(string token, out string? connectionId)
    {
        connectionId = null;
        try
        {
            var principal = _handler.ValidateToken(token, GetValidationParameters(), out _);
            connectionId = principal.FindFirstValue("connectionId");
            return connectionId is not null;
        }
        catch
        {
            return false;
        }
    }

    private SymmetricSecurityKey GetSigningKey()
    {
        var secret = _config["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not configured.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    private TokenValidationParameters GetValidationParameters() => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey         = GetSigningKey(),
        ValidateIssuer           = true,
        ValidIssuer              = _config["Jwt:Issuer"],
        ValidateAudience         = true,
        ValidAudience            = _config["Jwt:Audience"],
        ValidateLifetime         = true,
        ClockSkew                = TimeSpan.Zero
    };
}

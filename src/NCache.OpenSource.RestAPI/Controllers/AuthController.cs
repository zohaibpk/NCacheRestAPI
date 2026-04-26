using Alachisoft.NCache.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.OpenSource.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.OpenSource.RestAPI.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[Tags("Authentication")]
public class AuthController : ControllerBase
{
    private readonly IConnectionPool _pool;
    private readonly IJwtService _jwt;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IConnectionPool pool, IJwtService jwt, ILogger<AuthController> logger)
    {
        _pool   = pool;
        _jwt    = jwt;
        _logger = logger;
    }

    /// <summary>Connect to an NCache server and receive a bearer token.</summary>
    [HttpPost("connect")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Connect to NCache", Description = "Establishes a connection to the specified NCache server and returns a JWT bearer token.")]
    [ProducesResponseType(typeof(ApiResponse<ConnectResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 503)]
    public IActionResult Connect([FromBody] ConnectRequest request)
    {
        try
        {
            var options = new CacheConnectionOptions
            {
                ServerList = new List<ServerInfo> { new(request.ServerAddress, request.ServerPort) },
                ConnectionRetries = 2,
                RetryConnectionDelay = TimeSpan.FromSeconds(2)
            };

            var cache = CacheManager.GetCache(request.CacheName, options);
            var connectionId = _pool.AddConnection(cache, request.CacheName, request.ServerAddress, request.ServerPort);
            var token = _jwt.GenerateToken(connectionId, request.CacheName, request.ServerAddress, request.ServerPort, request.TokenExpiryHours);

            _logger.LogInformation("Connected: {CacheName}@{Server}", request.CacheName, request.ServerAddress);

            return Ok(ApiResponse<ConnectResponse>.Ok(new ConnectResponse
            {
                Token         = token,
                ExpiresAt     = DateTime.UtcNow.AddHours(request.TokenExpiryHours),
                CacheName     = request.CacheName,
                ServerAddress = request.ServerAddress,
                ServerPort    = request.ServerPort
            }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Connection failed: {CacheName}@{Server}", request.CacheName, request.ServerAddress);
            return StatusCode(503, ApiResponse.Fail($"Could not connect to NCache: {ex.Message}"));
        }
    }

    /// <summary>Disconnect and invalidate the current bearer token.</summary>
    [HttpDelete("disconnect")]
    [Authorize]
    [SwaggerOperation(Summary = "Disconnect from NCache")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    public IActionResult Disconnect()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null) return Unauthorized();

        _pool.RemoveConnection(connectionId);
        return Ok(ApiResponse.Ok());
    }

    /// <summary>Returns metadata about the current connection.</summary>
    [HttpGet("status")]
    [Authorize]
    [SwaggerOperation(Summary = "Connection status")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public IActionResult Status()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return Unauthorized();

        return Ok(ApiResponse<object>.Ok(new
        {
            entry.CacheName,
            entry.ServerAddress,
            entry.ServerPort,
            entry.CreatedAt,
            ConnectionId = connectionId
        }));
    }
}

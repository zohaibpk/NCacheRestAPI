using Alachisoft.NCache.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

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
    [SwaggerOperation(Summary = "Connect to NCache", Description = "Establishes a connection to the specified NCache server and returns a JWT bearer token for subsequent requests.")]
    [ProducesResponseType(typeof(ApiResponse<ConnectResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 400)]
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

            if (!string.IsNullOrWhiteSpace(request.NcacheUsername))
                options.UserCredentials = new Credentials(request.NcacheUsername, request.NcachePassword ?? string.Empty);

            var cache = CacheManager.GetCache(request.CacheName, options);
            var connectionId = _pool.AddConnection(cache, request.CacheName, request.ServerAddress, request.ServerPort);
            var token = _jwt.GenerateToken(connectionId, request.CacheName, request.ServerAddress, request.ServerPort, request.TokenExpiryHours);

            _logger.LogInformation("New connection established: {CacheName}@{Server}", request.CacheName, request.ServerAddress);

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
            _logger.LogError(ex, "Failed to connect to NCache: {CacheName}@{Server}", request.CacheName, request.ServerAddress);
            return StatusCode(503, ApiResponse.Fail($"Could not connect to NCache: {ex.Message}"));
        }
    }

    /// <summary>Disconnect and invalidate the current bearer token.</summary>
    [HttpDelete("disconnect")]
    [Authorize]
    [SwaggerOperation(Summary = "Disconnect from NCache", Description = "Closes the NCache connection and invalidates the current bearer token.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(401)]
    public IActionResult Disconnect()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null)
            return Unauthorized();

        _pool.RemoveConnection(connectionId);
        _logger.LogInformation("Connection {ConnectionId} disconnected", connectionId);
        return Ok(ApiResponse.Ok());
    }

    /// <summary>Returns basic info about the current connection without touching the cache.</summary>
    [HttpGet("status")]
    [Authorize]
    [SwaggerOperation(Summary = "Connection status", Description = "Returns metadata about the current authenticated connection.")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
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

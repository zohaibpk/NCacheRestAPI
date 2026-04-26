using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

[ApiController]
[Route("api/cache/admin")]
[Authorize]
[Produces("application/json")]
[Tags("Cache Administration")]
public class AdminController : ControllerBase
{
    private readonly IConnectionPool _pool;

    public AdminController(IConnectionPool pool) => _pool = pool;

    private ICacheService? ResolveService()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return null;
        return new Services.CacheService(entry.Cache, entry.CacheName, entry.ServerAddress, entry.ServerPort);
    }

    /// <summary>Return cache statistics including item count.</summary>
    [HttpGet("stats")]
    [SwaggerOperation(Summary = "Cache statistics", Description = "Returns cache name, server info, and current item count.")]
    [ProducesResponseType(typeof(ApiResponse<CacheStatsResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Stats()
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        return Ok(ApiResponse<CacheStatsResponse>.Ok(await svc.GetStatsAsync()));
    }

    /// <summary>Return the total number of items in the cache.</summary>
    [HttpGet("count")]
    [SwaggerOperation(Summary = "Item count", Description = "Returns the number of items currently in the cache.")]
    [ProducesResponseType(typeof(ApiResponse<long>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Count()
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        return Ok(ApiResponse<long>.Ok(await svc.CountAsync()));
    }

    /// <summary>Enumerate cache keys with pagination.</summary>
    [HttpGet("keys")]
    [SwaggerOperation(Summary = "List keys", Description = "Returns a paginated list of all keys in the cache. Use cautiously on large caches.")]
    [ProducesResponseType(typeof(ApiResponse<KeysResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Keys([FromQuery] int skip = 0, [FromQuery] int take = 100)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        return Ok(ApiResponse<KeysResponse>.Ok(await svc.GetKeysAsync(skip, Math.Clamp(take, 1, 1000))));
    }

    /// <summary>Remove all items from the cache.</summary>
    [HttpPost("clear")]
    [SwaggerOperation(Summary = "Clear cache", Description = "Removes every item from the cache. This operation is irreversible.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Clear()
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        await svc.ClearAsync();
        return Ok(ApiResponse.Ok());
    }
}

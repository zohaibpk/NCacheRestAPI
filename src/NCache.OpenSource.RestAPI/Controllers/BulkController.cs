using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.OpenSource.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.OpenSource.RestAPI.Controllers;

[ApiController]
[Route("api/cache/bulk")]
[Authorize]
[Produces("application/json")]
[Tags("Bulk Operations")]
public class BulkController : ControllerBase
{
    private readonly IConnectionPool _pool;

    public BulkController(IConnectionPool pool) => _pool = pool;

    private ICacheService? ResolveService()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return null;
        return new Services.CacheService(entry.Cache, entry.CacheName, entry.ServerAddress, entry.ServerPort);
    }

    /// <summary>Retrieve multiple items in a single round-trip.</summary>
    [HttpPost("get")]
    [SwaggerOperation(Summary = "Bulk get")]
    [ProducesResponseType(typeof(ApiResponse<BulkGetResponse>), 200)]
    public async Task<IActionResult> GetBulk([FromBody] BulkGetRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        return Ok(ApiResponse<BulkGetResponse>.Ok(await svc.GetBulkAsync(request.Keys)));
    }

    /// <summary>Add multiple items — each fails independently if the key exists.</summary>
    [HttpPost("add")]
    [SwaggerOperation(Summary = "Bulk add")]
    [ProducesResponseType(typeof(ApiResponse<BulkWriteResponse>), 200)]
    public async Task<IActionResult> AddBulk([FromBody] BulkWriteRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var items = request.Items.Select(i => (i.Key, i.Value, i.Expiry));
        return Ok(ApiResponse<BulkWriteResponse>.Ok(await svc.AddBulkAsync(items)));
    }

    /// <summary>Upsert multiple items.</summary>
    [HttpPut("insert")]
    [SwaggerOperation(Summary = "Bulk insert (upsert)")]
    [ProducesResponseType(typeof(ApiResponse<BulkWriteResponse>), 200)]
    public async Task<IActionResult> InsertBulk([FromBody] BulkWriteRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var items = request.Items.Select(i => (i.Key, i.Value, i.Expiry));
        return Ok(ApiResponse<BulkWriteResponse>.Ok(await svc.InsertBulkAsync(items)));
    }

    /// <summary>Remove multiple items in one call.</summary>
    [HttpPost("remove")]
    [SwaggerOperation(Summary = "Bulk remove")]
    [ProducesResponseType(typeof(ApiResponse<BulkRemoveResponse>), 200)]
    public async Task<IActionResult> RemoveBulk([FromBody] BulkRemoveRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        return Ok(ApiResponse<BulkRemoveResponse>.Ok(await svc.RemoveBulkAsync(request.Keys)));
    }
}

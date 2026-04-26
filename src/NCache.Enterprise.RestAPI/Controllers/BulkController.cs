using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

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
    [SwaggerOperation(Summary = "Bulk get", Description = "Retrieves multiple cache items in one call. Items not found will have null values.")]
    [ProducesResponseType(typeof(ApiResponse<BulkGetResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetBulk([FromBody] BulkGetRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var result = await svc.GetBulkAsync(request.Keys);
        return Ok(ApiResponse<BulkGetResponse>.Ok(result));
    }

    /// <summary>Add multiple items. Each item fails independently if its key already exists.</summary>
    [HttpPost("add")]
    [SwaggerOperation(Summary = "Bulk add", Description = "Adds multiple items atomically per-key. Keys that already exist are reported in the failures map.")]
    [ProducesResponseType(typeof(ApiResponse<BulkWriteResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> AddBulk([FromBody] BulkWriteRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var items = request.Items.Select(i => (i.Key, i.Value, i.Expiry, i.Tags, i.Group, i.SubGroup));
        var result = await svc.AddBulkAsync(items);
        return Ok(ApiResponse<BulkWriteResponse>.Ok(result));
    }

    /// <summary>Upsert multiple items.</summary>
    [HttpPut("insert")]
    [SwaggerOperation(Summary = "Bulk insert (upsert)", Description = "Inserts or overwrites multiple items in one call.")]
    [ProducesResponseType(typeof(ApiResponse<BulkWriteResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> InsertBulk([FromBody] BulkWriteRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var items = request.Items.Select(i => (i.Key, i.Value, i.Expiry, i.Tags, i.Group, i.SubGroup));
        var result = await svc.InsertBulkAsync(items);
        return Ok(ApiResponse<BulkWriteResponse>.Ok(result));
    }

    /// <summary>Remove multiple items in one call.</summary>
    [HttpPost("remove")]
    [SwaggerOperation(Summary = "Bulk remove", Description = "Removes multiple items. Any keys not found are silently skipped.")]
    [ProducesResponseType(typeof(ApiResponse<BulkRemoveResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RemoveBulk([FromBody] BulkRemoveRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var result = await svc.RemoveBulkAsync(request.Keys);
        return Ok(ApiResponse<BulkRemoveResponse>.Ok(result));
    }
}

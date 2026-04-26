using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

[ApiController]
[Route("api/cache")]
[Authorize]
[Produces("application/json")]
[Tags("Cache Items")]
public class CacheController : ControllerBase
{
    private readonly IConnectionPool _pool;

    public CacheController(IConnectionPool pool) => _pool = pool;

    private ICacheService? ResolveService()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return null;

        return new Services.CacheService(entry.Cache, entry.CacheName, entry.ServerAddress, entry.ServerPort);
    }

    /// <summary>Retrieve a single item by key.</summary>
    [HttpGet("{key}")]
    [SwaggerOperation(Summary = "Get item", Description = "Retrieves a cached item by key. Returns 404 if not found.")]
    [ProducesResponseType(typeof(ApiResponse<CacheItemResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Get(string key)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var value = await svc.GetAsync(key);
        if (value is null)
            return NotFound(ApiResponse.Fail($"Key '{key}' not found."));

        return Ok(ApiResponse<CacheItemResponse>.Ok(new CacheItemResponse { Key = key, Value = value, Found = true }));
    }

    /// <summary>Add a new item. Fails if the key already exists.</summary>
    [HttpPost]
    [SwaggerOperation(Summary = "Add item", Description = "Adds a new item to the cache. Returns 409 if the key already exists.")]
    [ProducesResponseType(typeof(ApiResponse), 201)]
    [ProducesResponseType(typeof(ApiResponse), 409)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Add([FromBody] CacheItemRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var added = await svc.AddAsync(request.Key, request.Value, request.Expiry, request.Tags, request.Group, request.SubGroup);
        if (!added)
            return Conflict(ApiResponse.Fail($"Key '{request.Key}' already exists. Use PUT to upsert."));

        return StatusCode(201, ApiResponse.Ok());
    }

    /// <summary>Insert (upsert) an item — adds if missing, replaces if present.</summary>
    [HttpPut]
    [SwaggerOperation(Summary = "Insert (upsert) item", Description = "Inserts an item into the cache. Overwrites any existing value for the same key.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Insert([FromBody] CacheItemRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        await svc.InsertAsync(request.Key, request.Value, request.Expiry, request.Tags, request.Group, request.SubGroup);
        return Ok(ApiResponse.Ok());
    }

    /// <summary>Remove a single item by key.</summary>
    [HttpDelete("{key}")]
    [SwaggerOperation(Summary = "Remove item", Description = "Removes an item from the cache. Returns 404 if not found.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(typeof(ApiResponse), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Remove(string key)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var removed = await svc.RemoveAsync(key);
        if (!removed)
            return NotFound(ApiResponse.Fail($"Key '{key}' not found."));

        return Ok(ApiResponse.Ok());
    }

    /// <summary>Check whether a key exists without retrieving the value.</summary>
    [HttpHead("{key}")]
    [SwaggerOperation(Summary = "Contains (key exists check)", Description = "Returns 200 if the key exists, 404 otherwise. No body is returned.")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Contains(string key)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var exists = await svc.ContainsAsync(key);
        return exists ? Ok() : NotFound();
    }

    /// <summary>Atomically retrieve and remove an item.</summary>
    [HttpPost("{key}/get-and-remove")]
    [SwaggerOperation(Summary = "Get and remove item", Description = "Atomically retrieves and removes the item. Returns 404 if not found.")]
    [ProducesResponseType(typeof(ApiResponse<CacheItemResponse>), 200)]
    [ProducesResponseType(typeof(ApiResponse), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetAndRemove(string key)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var value = await svc.GetAndRemoveAsync(key);
        if (value is null)
            return NotFound(ApiResponse.Fail($"Key '{key}' not found."));

        return Ok(ApiResponse<CacheItemResponse>.Ok(new CacheItemResponse { Key = key, Value = value, Found = true }));
    }
}

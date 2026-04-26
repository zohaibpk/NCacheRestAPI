using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

[ApiController]
[Route("api/cache/tags")]
[Authorize]
[Produces("application/json")]
[Tags("Tag Operations (Enterprise)")]
public class TagsController : ControllerBase
{
    private readonly IConnectionPool _pool;

    public TagsController(IConnectionPool pool) => _pool = pool;

    private ICacheService? ResolveService()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return null;
        return new Services.CacheService(entry.Cache, entry.CacheName, entry.ServerAddress, entry.ServerPort);
    }

    /// <summary>Get all cache keys matching the specified tags.</summary>
    [HttpPost("keys")]
    [SwaggerOperation(Summary = "Get keys by tag", Description = "Returns the keys of all cache items matching the given tags. Use SearchOption=All to require every tag; Any for at least one.")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<string>>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetKeys([FromBody] TagOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var keys = await svc.GetKeysByTagAsync(request.Tags, request.SearchOption);
        return Ok(ApiResponse<IEnumerable<string>>.Ok(keys));
    }

    /// <summary>Get all items matching the specified tags.</summary>
    [HttpPost("items")]
    [SwaggerOperation(Summary = "Get items by tag", Description = "Returns the full key/value pairs for all items matching the given tags.")]
    [ProducesResponseType(typeof(ApiResponse<TagItemsResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetItems([FromBody] TagOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var result = await svc.GetByTagAsync(request.Tags, request.SearchOption);
        return Ok(ApiResponse<TagItemsResponse>.Ok(result));
    }

    /// <summary>Remove all items matching the specified tags.</summary>
    [HttpPost("remove")]
    [SwaggerOperation(Summary = "Remove items by tag", Description = "Removes all cache items that match the given tags according to the search option.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Remove([FromBody] TagOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        await svc.RemoveByTagAsync(request.Tags, request.SearchOption);
        return Ok(ApiResponse.Ok());
    }
}

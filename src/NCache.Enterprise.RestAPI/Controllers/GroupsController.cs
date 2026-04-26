using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NCache.Common.DTOs.Requests;
using NCache.Common.DTOs.Responses;
using NCache.Enterprise.RestAPI.Services;
using Swashbuckle.AspNetCore.Annotations;

namespace NCache.Enterprise.RestAPI.Controllers;

[ApiController]
[Route("api/cache/groups")]
[Authorize]
[Produces("application/json")]
[Tags("Group Operations (Enterprise)")]
public class GroupsController : ControllerBase
{
    private readonly IConnectionPool _pool;

    public GroupsController(IConnectionPool pool) => _pool = pool;

    private ICacheService? ResolveService()
    {
        var connectionId = User.FindFirst("connectionId")?.Value;
        if (connectionId is null || !_pool.TryGetConnection(connectionId, out var entry) || entry is null)
            return null;
        return new Services.CacheService(entry.Cache, entry.CacheName, entry.ServerAddress, entry.ServerPort);
    }

    /// <summary>Get all items belonging to a group (and optional sub-group).</summary>
    [HttpPost("items")]
    [SwaggerOperation(Summary = "Get group data", Description = "Returns all key/value pairs in the specified group or sub-group.")]
    [ProducesResponseType(typeof(ApiResponse<BulkGetResponse>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetGroupData([FromBody] GroupOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var result = await svc.GetGroupDataAsync(request.Group, request.SubGroup);
        return Ok(ApiResponse<BulkGetResponse>.Ok(result));
    }

    /// <summary>Get all keys belonging to a group (and optional sub-group).</summary>
    [HttpPost("keys")]
    [SwaggerOperation(Summary = "Get group keys", Description = "Returns all cache keys belonging to the specified group or sub-group.")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<string>>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetGroupKeys([FromBody] GroupOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        var keys = await svc.GetGroupKeysAsync(request.Group, request.SubGroup);
        return Ok(ApiResponse<IEnumerable<string>>.Ok(keys));
    }

    /// <summary>Remove all items belonging to a group (and optional sub-group).</summary>
    [HttpPost("remove")]
    [SwaggerOperation(Summary = "Remove group", Description = "Removes all cache items in the specified group or sub-group.")]
    [ProducesResponseType(typeof(ApiResponse), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RemoveGroup([FromBody] GroupOperationRequest request)
    {
        var svc = ResolveService();
        if (svc is null) return Unauthorized();

        await svc.RemoveGroupAsync(request.Group, request.SubGroup);
        return Ok(ApiResponse.Ok());
    }
}

using Asp.Versioning;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Delivery.Controllers.Content;
using Umbraco.Cms.Api.Delivery.Routing;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace <Namespace>;

/// <summary>
/// GET /umbraco/delivery/api/v2/<RoutePrefix>/legacy/{id}: a content item by its integer node id,
/// for front ends migrating from links that carry one. Returns the same JSON as /content/item/{key},
/// with the same access rules, preview, disallowed types, expansion and output cache.
/// </summary>
[ApiVersion("2.0")]
[VersionedDeliveryApiRoute("<RoutePrefix>")]
[ApiExplorerSettings(GroupName = "<SwaggerGroup>")]
public sealed class LegacyIdContentApiController : ContentApiItemControllerBase
{
    private readonly IIdKeyMap _idKeyMap;
    private readonly IRequestMemberAccessService _requestMemberAccessService;

    public LegacyIdContentApiController(
        IApiPublishedContentCache apiPublishedContentCache,
        IApiContentResponseBuilder apiContentResponseBuilder,
        IIdKeyMap idKeyMap,
        IRequestMemberAccessService requestMemberAccessService)
        : base(apiPublishedContentCache, apiContentResponseBuilder)
    {
        _idKeyMap = idKeyMap;
        _requestMemberAccessService = requestMemberAccessService;
    }

    [HttpGet("legacy/{id:int}")]
    [MapToApiVersion("2.0")]
    [ProducesResponseType(typeof(IApiContentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ByLegacyId(int id)
    {
        Attempt<Guid> key = _idKeyMap.GetKeyForId(id, UmbracoObjectTypes.Document);
        if (key.Success is false)
        {
            return NotFound();
        }

        // ApiPublishedContentCache, not IPublishedContentCache: it applies preview and the
        // (dis)allowed content types.
        IPublishedContent? content = await ApiPublishedContentCache.GetByIdAsync(key.Result);
        if (content is null)
        {
            return NotFound();
        }

        // Without this, member-protected content is served to anyone who asks for its id.
        IActionResult? denied = await HandleMemberAccessAsync(content, _requestMemberAccessService);
        if (denied is not null)
        {
            return denied;
        }

        IApiContentResponse? response = ApiContentResponseBuilder.Build(content);
        if (response is null)
        {
            return NotFound();
        }

        // Lets output caching evict this response when the item is republished.
        SetOutputCacheContent(content);
        return Ok(response);
    }
}

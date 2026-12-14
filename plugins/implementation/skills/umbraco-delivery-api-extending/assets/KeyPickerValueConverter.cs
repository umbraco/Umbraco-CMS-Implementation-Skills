using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models.DeliveryApi;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;

namespace <Namespace>;

/// <summary>
/// Delivery API output for a custom property editor that stores one content key. Razor gets a Guid?;
/// the Delivery API gets { id } and, when the caller expands the property, { id, name, route }.
/// Found by type scanning; rename it after your editor.
/// </summary>
public sealed class KeyPickerValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
    private readonly IApiPublishedContentCache _apiPublishedContentCache;
    private readonly IApiContentRouteBuilder _apiContentRouteBuilder;

    public KeyPickerValueConverter(
        IApiPublishedContentCache apiPublishedContentCache,
        IApiContentRouteBuilder apiContentRouteBuilder)
    {
        _apiPublishedContentCache = apiPublishedContentCache;
        _apiContentRouteBuilder = apiContentRouteBuilder;
    }

    public override bool IsConverter(IPublishedPropertyType propertyType)
        => propertyType.EditorAlias == "<PropertyEditorAlias>";

    public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(Guid?);

    public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.Element;

    public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        => Guid.TryParse(source?.ToString(), out Guid key) ? key : null;

    // The shallow output depends only on the stored value. The expanded one reads other content and the
    // request's preview state, so it is not cached. (Snapshot, in the docs, is obsolete in Umbraco 17.)
    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.Element;

    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevelForExpansion(IPublishedPropertyType propertyType)
        => PropertyCacheLevel.None;

    public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType) => typeof(PickedItem);

    public object? ConvertIntermediateToDeliveryApiObject(
        IPublishedElement owner,
        IPublishedPropertyType propertyType,
        PropertyCacheLevel referenceCacheLevel,
        object? inter,
        bool preview,
        bool expanding)
    {
        if (inter is not Guid key)
        {
            return null;
        }

        if (expanding is false)
        {
            return new PickedItem { Id = key };
        }

        // The API cache applies preview and the (dis)allowed content types, so a hidden type's name
        // and route never leak through the picker.
        IPublishedContent? content = _apiPublishedContentCache.GetById(key);
        return content is null
            ? new PickedItem { Id = key }
            : new PickedItem { Id = key, Name = content.Name, Route = _apiContentRouteBuilder.Build(content) };
    }
}

public sealed class PickedItem
{
    public Guid Id { get; init; }

    public string? Name { get; init; }

    public IApiContentRoute? Route { get; init; }
}

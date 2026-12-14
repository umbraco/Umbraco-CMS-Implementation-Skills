# Delivery API output for a custom property editor

Read this to change what a custom property editor's value looks like in the Delivery API JSON, or to
make it respond to `expand`, without changing what Razor gets.

## Building blocks (fetch the docs before implementing)

- **`IDeliveryApiPropertyValueConverter` and expansion** —
  [Custom property editors support](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/custom-property-editors-support.md)
- **Property value converters in general** —
  [Property value converters](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/backoffice-extensions/property-editors/property-value-converters.md)

## How it works

- Without a converter the Delivery API outputs the stored value as-is. A converter that implements
  `IDeliveryApiPropertyValueConverter` as well as `IPropertyValueConverter` gets its own API output;
  Razor keeps using `ConvertIntermediateToObject`.
- Umbraco passes `expanding: true` only when the caller asked for this property in `expand`
  (`properties[alias]` or `properties[$all]`). Keep the unexpanded output cheap and do lookups only
  when expanding.
- `GetDeliveryApiPropertyCacheLevel` covers the unexpanded output; `...ForExpansion` the expanded
  one, which usually depends on other content and the request's preview state.
- Converters are found by type scanning. `IsConverter` matches on the editor alias. A converter that
  matches a built-in editor replaces Umbraco's own converter for it, in Razor as well as the Delivery
  API, so target the custom editor's alias only.

## Steps

1. Copy [`KeyPickerValueConverter.cs`](../assets/KeyPickerValueConverter.cs) and its `PickedItem`
   model. Rename them after the user's editor, replace `<PropertyEditorAlias>` with the editor's
   alias, and change `ConvertSourceToIntermediate` and the model to what the editor stores.
2. Build, restart, and request an item that uses the property, with and without
   `?expand=properties[<alias>]`. The two responses should differ only in the expanded detail.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `GetDeliveryApiPropertyCacheLevelForExpansion` returning `PropertyCacheLevel.Snapshot` | `Snapshot` is obsolete in 17 ("Caching no longer supports snapshotting"): warning CS0618 | `PropertyCacheLevel.None` when the expanded output reads other content |
| Expanding through `IPublishedContentCache.GetById(id)` | Skips the Delivery API's preview handling and its (dis)allowed content types, so a hidden type's name and route can appear in the expanded output | `IApiPublishedContentCache.GetById(key)`, as in the asset |

## Done

Tell the user: the alias the converter handles, the JSON with and without `expand`, that Razor output
is unchanged, and the request that showed it, or that none was sent.

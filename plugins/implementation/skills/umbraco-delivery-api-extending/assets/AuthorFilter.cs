using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;

namespace <Namespace>;

/// <summary>
/// filter=<FilterName>:{key}[,{key}...] returns items whose picker property holds any of the keys.
/// Rename the class after your own property. Found by type scanning, so it needs no registration,
/// but DeliveryApiContentIndex must be rebuilt after deploying it, or the field is empty.
/// </summary>
public sealed class AuthorFilter : IFilterHandler, IContentIndexHandler
{
    private const string Specifier = "<FilterName>:";

    // Shares one namespace with Umbraco's own index fields (name, contentType, level, sortOrder,
    // createDate, updateDate, ...). On a clash the first handler wins, so keep a prefix.
    private const string FieldName = "<FilterFieldName>";

    private const string PickerPropertyAlias = "<PickerPropertyAlias>";

    public bool CanHandle(string query)
        => query.StartsWith(Specifier, StringComparison.OrdinalIgnoreCase);

    public FilterOption BuildFilterOption(string filter)
    {
        // A StringRaw field matches exactly, so normalise to the lower-case "D" form the index holds.
        string[] keys = filter[Specifier.Length..]
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => Guid.TryParse(value, out Guid key) ? key.ToString("D") : value)
            .ToArray();

        return new FilterOption { FieldName = FieldName, Values = keys, Operator = FilterOperation.Is };
    }

    public IEnumerable<IndexFieldValue> GetFieldValues(IContent content, string? culture)
    {
        IProperty? property = content.Properties.FirstOrDefault(p => p.Alias == PickerPropertyAlias);
        if (property is null)
        {
            return [];
        }

        // The index is rebuilt from IContent on every save, so read the published value: the default
        // is the draft, which would let the API filter on edits nobody has published.
        string? valueCulture = property.PropertyType.VariesByCulture() ? culture : null;
        var stored = property.GetValue(valueCulture, published: true) as string;

        // Content pickers and multinode treepickers store UDIs, comma-separated when there are several.
        object[] keys = (stored ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => UdiParser.TryParse(value, out Udi? udi) && udi is GuidUdi guidUdi
                ? guidUdi.Guid.ToString("D")
                : null)
            .OfType<object>()
            .ToArray();

        return keys.Length == 0
            ? []
            : [new IndexFieldValue { FieldName = FieldName, Values = keys }];
    }

    public IEnumerable<IndexField> GetFields()
        => [new IndexField { FieldName = FieldName, FieldType = FieldType.StringRaw, VariesByCulture = false }];
}

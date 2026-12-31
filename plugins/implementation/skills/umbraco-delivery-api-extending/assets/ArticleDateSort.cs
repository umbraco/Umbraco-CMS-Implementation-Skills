using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;

namespace <Namespace>;

/// <summary>
/// sort=<SortName>:asc|desc orders items by a date property. Rename the class after your own
/// property. Found by type scanning; rebuild DeliveryApiContentIndex after deploying it.
/// </summary>
public sealed class ArticleDateSort : ISortHandler, IContentIndexHandler
{
    private const string Specifier = "<SortName>:";
    private const string FieldName = "<SortFieldName>";
    private const string DatePropertyAlias = "<DatePropertyAlias>";

    public bool CanHandle(string query)
        => query.StartsWith(Specifier, StringComparison.OrdinalIgnoreCase);

    public SortOption BuildSortOption(string sort)
        => new()
        {
            FieldName = FieldName,
            Direction = sort[Specifier.Length..].StartsWith("asc", StringComparison.OrdinalIgnoreCase)
                ? Direction.Ascending
                : Direction.Descending,
        };

    public IEnumerable<IndexFieldValue> GetFieldValues(IContent content, string? culture)
    {
        IProperty? property = content.Properties.FirstOrDefault(p => p.Alias == DatePropertyAlias);
        if (property is null)
        {
            return [];
        }

        // Published value: the index is rebuilt from IContent on every save, and GetValue's default is the draft.
        object? stored = property.GetValue(property.PropertyType.VariesByCulture() ? culture : null, published: true);
        DateTime? date = stored switch
        {
            DateTime dateTime => dateTime,
            DateTimeOffset offset => offset.UtcDateTime,
            string text when DateTime.TryParse(text, out DateTime parsed) => parsed,
            _ => null,
        };

        return date is null
            ? []
            : [new IndexFieldValue { FieldName = FieldName, Values = [date.Value] }];
    }

    // Date, not a string type: only Date and Number fields sort and range-filter as values.
    public IEnumerable<IndexField> GetFields()
        => [new IndexField { FieldName = FieldName, FieldType = FieldType.Date, VariesByCulture = false }];
}

namespace Acme.CachingEval;

public sealed record CardQuery(string SiteKey, string Culture, string Category, int Count);

public sealed record SupplierCard(string Sku, string Title, decimal Price);

public interface ISupplierCatalog
{
    int CallCount { get; }

    IReadOnlyList<SupplierCard> GetCards(CardQuery query);
}

public interface IVisitAnswerSource
{
    int CallCount { get; }

    string GetAnswer(Guid contentKey);
}

public interface ITopicLabelSource
{
    int CallCount { get; }

    string? GetLabel(Guid contentKey);
}

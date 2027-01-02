using System.Collections.Concurrent;

namespace Acme.CachingEval;

// Intentionally problematic starting point: one shared static entry ignores every query dimension.
public sealed class SupplierCardListService
{
    private static readonly ConcurrentDictionary<string, IReadOnlyList<SupplierCard>> Entries = new();
    private readonly ISupplierCatalog _catalog;

    public SupplierCardListService(ISupplierCatalog catalog) => _catalog = catalog;

    public IReadOnlyList<SupplierCard> GetCards(CardQuery query)
        => Entries.GetOrAdd("supplier-cards", _ => _catalog.GetCards(query));
}

// Intentionally problematic starting point: request-local answers survive for the process lifetime.
public sealed class VisitAnswerLookup
{
    private static readonly ConcurrentDictionary<Guid, string> Answers = new();
    private readonly IVisitAnswerSource _source;

    public VisitAnswerLookup(IVisitAnswerSource source) => _source = source;

    public string GetAnswer(Guid contentKey)
        => Answers.GetOrAdd(contentKey, key => _source.GetAnswer(key));
}

// Intentionally problematic starting point: no expiration and no invalidation owner.
public sealed class TopicLabelLookup
{
    private static readonly ConcurrentDictionary<Guid, string?> Labels = new();
    private readonly ITopicLabelSource _source;

    public TopicLabelLookup(ITopicLabelSource source) => _source = source;

    public string? GetLabel(Guid contentKey)
        => Labels.GetOrAdd(contentKey, key => _source.GetLabel(key));
}

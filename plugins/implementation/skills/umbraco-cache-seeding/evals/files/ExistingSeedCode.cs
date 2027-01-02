using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Infrastructure.HybridCache;

namespace Acme.CachingEval;

// Intentionally problematic starting point: recursively seeds every descendant without a bound.
public sealed class EverythingBelowHomeSeedKeyProvider : IDocumentSeedKeyProvider
{
    private readonly IDocumentNavigationQueryService _navigation;

    public EverythingBelowHomeSeedKeyProvider(IDocumentNavigationQueryService navigation)
        => _navigation = navigation;

    public ISet<Guid> GetSeedKeys()
    {
        var keys = new HashSet<Guid>();
        Collect(KnownSeedKeys.HomePage, keys);
        return keys;
    }

    private void Collect(Guid key, HashSet<Guid> keys)
    {
        if (!keys.Add(key))
        {
            return;
        }

        if (_navigation.TryGetChildrenKeys(key, out IEnumerable<Guid>? children))
        {
            foreach (var child in children)
            {
                Collect(child, keys);
            }
        }
    }
}

namespace Acme.CachingEval;

public sealed record DirectoryEntry(int Id, Guid Key, string Name, bool Removed);

public interface ICardSummaryLocalCache
{
    int ClearCount { get; }

    void Set(Guid contentKey, string summary);

    bool TryGet(Guid contentKey, out string? summary);

    void Clear(Guid contentKey);

    void ClearAll();
}

public interface IProductDirectoryStore
{
    DirectoryEntry? GetByKey(Guid key);

    IReadOnlyList<DirectoryEntry> GetBranch(Guid rootKey);
}

public interface IProductEntryChangeSink
{
    void EntryChanged(DirectoryEntry entry);
}

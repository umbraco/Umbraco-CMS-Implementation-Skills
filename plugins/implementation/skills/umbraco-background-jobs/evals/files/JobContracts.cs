namespace SchedulingEval;

public sealed record SupplierImportResult(int RecordsRead, int RecordsChanged);

public interface ISupplierFeed
{
    Task<SupplierImportResult> ImportAsync(CancellationToken cancellationToken);
}

public interface ISupportRepair
{
    Task<int> RepairAsync(CancellationToken cancellationToken);
}
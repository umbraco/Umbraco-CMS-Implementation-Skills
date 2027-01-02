using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace SchedulingEval;

public sealed class SupplierImportJob : RecurringBackgroundJobBase, ITriggerableRecurringBackgroundJob
{
    private readonly ISupplierFeed _supplierFeed;

    public override ServerRole[] ServerRoles => Enum.GetValues<ServerRole>();

    public SupplierImportJob(ISupplierFeed supplierFeed)
        : base(TimeSpan.FromMinutes(20))
    {
        _supplierFeed = supplierFeed;
    }

    public override async Task RunJobAsync(CancellationToken cancellationToken)
    {
        await _supplierFeed.ImportAsync(CancellationToken.None);
    }
}

public sealed class SupportRepairJob : RecurringBackgroundJobBase, ITriggerableRecurringBackgroundJob
{
    private readonly ISupportRepair _supportRepair;

    public SupportRepairJob(ISupportRepair supportRepair)
        : base(Timeout.InfiniteTimeSpan)
    {
        _supportRepair = supportRepair;
    }

    public override async Task RunJobAsync(CancellationToken cancellationToken)
    {
        await _supportRepair.RepairAsync(CancellationToken.None);
    }
}

[ApiController]
[Route("support/jobs")]
public sealed class JobControlController : ControllerBase
{
    private readonly IRecurringBackgroundJobTrigger<SupplierImportJob> _supplierImportTrigger;
    private readonly IRecurringBackgroundJobTrigger<SupportRepairJob> _supportRepairTrigger;

    public JobControlController(
        IRecurringBackgroundJobTrigger<SupplierImportJob> supplierImportTrigger,
        IRecurringBackgroundJobTrigger<SupportRepairJob> supportRepairTrigger)
    {
        _supplierImportTrigger = supplierImportTrigger;
        _supportRepairTrigger = supportRepairTrigger;
    }

    [Authorize]
    [HttpPost("supplier-import/run")]
    public IActionResult RunSupplierImport()
    {
        bool accepted = _supplierImportTrigger.TriggerExecution();
        return accepted ? Accepted() : NotFound();
    }

    [Authorize]
    [HttpPost("support-repair/run")]
    public IActionResult RunSupportRepair()
    {
        bool accepted = _supportRepairTrigger.TriggerExecution();
        return accepted ? Accepted() : NotFound();
    }
}
# B: Built-in scheduling

## When to choose this approach

Use this for developer-owned recurring, on-demand or manual-only jobs. For automation
workflows or backoffice management, use [A: Umbraco Automate](approach-a-automate.md).

## Building blocks

Fetch [Scheduling](https://docs.umbraco.com/umbraco-cms/17.latest/extend-your-project/server-side-extensions/scheduling.md)
before implementing. Read the sections needed for the task; do not reproduce the page here.

| Need | Section on the Scheduling page |
|---|---|
| Recurring job and registration | Example; Registering with a composer |
| Dependencies or changing the period | Example with dependency injection; Complex example |
| Startup or a job that never runs | Delay; IgnoredDelay; ServerRoles; Base Classes |
| Run now or timer reset | On-demand triggering; Controlling the next execution |
| No automatic execution | Manual-only jobs; Opting in to manual triggering |
| Lifecycle diagnostics | Notifications |
| Several backoffice nodes | Background jobs when load balancing the backoffice |

For deployment details, fetch [Load balancing](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/infrastructure-and-ops/server-setup/load-balancing.md)
and, when needed, [Distributed jobs settings](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/configuration/distributedjobssettings.md).

## Docs corrections

| Documentation statement | Checked behavior for Umbraco 17.5.3 |
|---|---|
| The Scheduling page says `NextExecutionStrategy.Reset` waits "a full period" after the triggered execution. | In [`RecurringHostedServiceBase` at `release-17.5.3`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.5.3/src/Umbraco.Infrastructure/HostedServices/RecurringHostedServiceBase.cs), `Reset` returns the period as the next delay basis, and the host subtracts the triggered execution's elapsed time before waiting. The practical interval is start-to-start, not completion-to-start. Recheck the installed version before relying on this detail. |

## Implementation sequence

1. Establish interval, startup behaviour, topology and requested trigger behaviour. Follow
   Example and Registering with a composer using the installed API. Prefer the documented
   `RecurringBackgroundJobBase` and cancellation-aware execution where available. Pass
   cancellation to async work; do not replace the tutorial with a separate timer framework.
2. Use `umbraco-services` for no-request content access and scoped dependencies. Do not
   capture a scoped reader or request state in a singleton job. Replace the tutorial's
   recycle-bin deletion with the user's work; use a harmless action for verification.
3. Follow Scheduling for triggering and next-execution strategies. Manual-only work needs
   both `Period` and startup `Delay` disabled, the triggerable marker and normal registration.
   Disabling the period alone can leave a startup run. Use the host's trigger API, not a
   direct job-method call. Trigger acceptance is not completion or active-work cancellation.
   For the next automatic execution, distinguish the default resume behavior, resetting the
   schedule, replacing the next tick, and supplying a custom delay. **Do not describe
   `NextExecutionStrategy.Reset` or the custom-delay overload as a full quiet period after the
   triggered work finishes.** In the Umbraco 17.5.3 host they become the next cycle's delay
   basis and the host subtracts the triggered execution time, so the interval is measured from
   execution start toward the next start. They prevent the old imminent tick, but a long-running
   job has a correspondingly shorter quiet period after completion. If the business requirement
   is strictly "wait X after completion", say that these built-in trigger overloads do not
   guarantee that and design/verify a separate scheduling mechanism instead of rounding the
   behavior up in the handover.
4. Select roles for the actual topology. When load balancing the backoffice, every backoffice
   server has `SchedulingPublisher`, so ordinary Single/SchedulingPublisher filtering is not
   a distributed lock. For one-at-a-time work in that topology, implement
   `IDistributedBackgroundJob` and register it as `AddSingleton<IDistributedBackgroundJob, TJob>()`.
   It is database-tracked and separate from the recurring-job host: it has no
   `IRecurringBackgroundJobTrigger<TJob>` support, so do not reuse that API or promise the
   same manual controls. Give the job a stable unique `Name`, implement the cancellation-aware
   overload, and understand `startup + delay + period`, polling, stale-job recovery and the
   fact that the executing node can change. Choose all-server recurring execution deliberately
   when the work is genuinely per-node.
5. Build and verify in an approved environment: registration, startup, a scheduled/manual
   execution, next execution after reset, and shutdown cancellation as applicable. For
   ignored runs, check roles, MainDom and runtime readiness before shortening delays. For
   distributed work, inspect the documented database timestamps/settings only in an approved
   environment; never connect to a database merely to prove this skill. Use
   `umbraco-notifications` for lifecycle handlers, following the Scheduling page's
   restrictions on Umbraco services during startup and ignored notifications.
## Done

Name the job/registration, startup behaviour, execution mode and allowed roles. Explain
trigger acceptance versus completion, next-execution behaviour and topology limitations.
Report checks actually performed and give follow-up checks for anything not run.

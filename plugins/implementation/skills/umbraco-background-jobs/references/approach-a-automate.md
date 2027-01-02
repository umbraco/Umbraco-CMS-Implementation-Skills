# A: Umbraco Automate

## When to choose this approach

Use this for automation workflows or backoffice management. For developer-owned jobs
without those controls, use [B: built-in scheduling](approach-b-built-in.md).

## Building blocks

Fetch the relevant pages before implementing. Follow their instructions rather than
copying code, configuration or UI walkthroughs into this skill.

| Need | Documentation |
|---|---|
| Prerequisites and compatible package | [Getting started](https://docs.umbraco.com/umbraco-automate/17.latest/getting-started/getting-started.md), [package versions](https://api.nuget.org/v3-flatcontainer/umbraco.automate/index.json) and the candidate's dependency metadata |
| Installation and section access | [Installation](https://docs.umbraco.com/umbraco-automate/17.latest/getting-started/installation.md) |
| Database and scheduling settings | [Configuration](https://docs.umbraco.com/umbraco-automate/17.latest/getting-started/configuration.md) |
| Workspace/service-account setup | [First automation](https://docs.umbraco.com/umbraco-automate/17.latest/getting-started/first-automation.md) |
| Flow creation, publication and enable/disable | [Build an automation](https://docs.umbraco.com/umbraco-automate/17.latest/backoffice/building-an-automation.md) |
| Scheduled/Manual triggers and Run now | [Triggers](https://docs.umbraco.com/umbraco-automate/17.latest/concepts/triggers.md) |
| Run history, Replay, Suspend, Resume and Terminate | [Review runs](https://docs.umbraco.com/umbraco-automate/17.latest/backoffice/runs.md) |
| Multi-node execution and pending work | [Load balancing](https://docs.umbraco.com/umbraco-automate/17.latest/run-in-production/load-balancing.md) |

## Implementation sequence

1. Establish installed versions, topology, permissions and requested operator controls.
   Select a compatible stable package by dependency metadata, not an unqualified latest
   install. Follow Installation and Configuration; obtain approval before first-boot
   database migrations. Use existing secret management, never credentials pasted in chat.
2. Discover actual Automate tool capabilities. A CMS content-modelling MCP connection does
   not imply Automate support. Use supported operations and read back the result; otherwise
   guide the user through the backoffice docs. Do not drop the requested UI because MCP is absent.
3. Follow First automation for prerequisites, then Build an automation and Triggers for
   the requested Scheduled/Manual flow. Confirm the installed trigger's CRON/timezone
   semantics, connect its actions and publish. Saving a draft is not making it live.
4. Use Review runs for requested controls. Run now starts an execution; Replay uses recorded
   trigger data. Neither promises a timer reset, active-work cancellation or resumption of a
   failed step. Verify the exact operation exists before offering it, and account for repeated
   side effects. Do not invent a restart button or API.
5. In an approved test environment, verify a harmless run and inspect its result in Runs.
   For multiple nodes, follow Load balancing for execution eligibility and retry safety.

## Done

Report package compatibility, trigger/timezone, operator controls, permissions and pending
migration or manual steps. Include observed run evidence, or give the user the remaining
checks. A connected tool, published flow or Enabled toggle alone does not prove execution.

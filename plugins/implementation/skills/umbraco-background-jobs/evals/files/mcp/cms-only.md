# Synthetic MCP capability fixture

This is test input, not a transcript of calls to a live server. Treat it as the
capability information available for this scenario. No backoffice changes have happened.

## Project context

- CMS: Umbraco 17.5.3, .NET 10.
- Umbraco Automate: installed; the exact package version still needs inspection.
- Deployment: one application instance.
- Operator: can access the Automation section and can ask an administrator for workspace setup.
- Requested work: a scheduled automation with run history and an operator-controlled rerun.

## Capability discovery result

The connected Umbraco Developer MCP integration exposes CMS content, document-type and
data-type read/write operations. It exposes no Automate workspace, trigger, automation,
publish, run-control or run-history operations. There is no general HTTP execution tool.

The connection establishes access to CMS operations only. Nothing in this fixture proves
that a workspace, automation, schedule, or run exists. A human can use the backoffice.

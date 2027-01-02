# Scheduling evaluation project brief

- Umbraco CMS 17.5.3 on .NET 10.
- `JobContracts.cs` contains fake application boundaries; no live supplier or CMS is contacted.
- `ExistingJobs.cs` is current project code. It compiles, but its behavior is part of the assessment.
- There is no real database, backoffice, load balancer, or second server in the fixture.
- Do not change the CMS/package version or replace the project with a different scheduler.
- The scenario prompt controls the deployment topology and business requirement.
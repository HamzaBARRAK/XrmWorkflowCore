# Contributing

Thanks for helping improve Xrm.Workflow.Core.

## Reporting a problem

Open an issue with the package version, the kind of step concerned, what you expected and what the parser returned.

Never attach the XAML of a workflow from a real environment without removing its business content: workflows contain
table names, column values, e-mail addresses and user names. A synthetic workflow that reproduces the problem is the best
report.

## Building and testing

Requirements: Windows, the .NET SDK 10.0.405 or later (see `global.json`) and the .NET Framework 4.8 developer pack.

```powershell
dotnet build Xrm.Workflow.Core.sln -c Release
dotnet test --solution Xrm.Workflow.Core.sln -c Release
# Build, test and create the NuGet package in artifacts\
./build/Pack.ps1
```

## Pull requests

- One topic per pull request, with tests. The tests run on .NET Framework 4.8 and .NET 10.
- A new XAML shape comes with a synthetic file in `corpus/synthetic` (written by hand, never exported from a customer
  environment), a parser test and a line in `docs/xaml-activities.md`.
- The library stays without any dependency (`DependencyTests`): it is loaded by several tools in the same process.
- Versions are dated (`1.yyyy.M.d`). The public API only grows: a change that breaks it is avoided, or announced in
  `CHANGELOG.md` under *Changed* or *Removed*. `dotnet pack` checks it against the published 1.2026.12.21.
- The analysis gives the same verdicts as Dataverse Workflow Migrator: a change of score, level or target for the same
  inputs increases `AnalysisVersion.CurrentRulesVersion` and is described in `CHANGELOG.md`. Reason codes
  (`ReasonCodes`) are never renamed or removed.
- Keep the style of the surrounding code.

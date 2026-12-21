## What and why

<!-- The change and the reason for it. Link the issue if there is one. -->

## Checklist

- [ ] Tests added or updated; `dotnet test --solution Xrm.Workflow.Core.sln -c Release` passes (.NET Framework 4.8 and .NET 10).
- [ ] A new XAML shape comes with a synthetic file in `corpus/synthetic` (no data from a real environment) and a line in
      `docs/xaml-activities.md`.
- [ ] XML documentation on every new public type and member.
- [ ] `CHANGELOG.md` updated under *Unreleased*; a breaking change of the public model is marked as such.
- [ ] Still no dependency (`DependencyTests`).

# Changelog

NuGet package `HamzaBarrak.Xrm.Workflow.Core`. [Semantic versioning](https://semver.org).

## 1.0.0

First version, extracted with its history from Dataverse Workflow Migrator 1.2026.12.20.

- `WorkflowXamlParser.Parse`: reads the XAML of a classic workflow into steps; never executes it, never throws.
- Steps: create, update, assign, change status, send e-mail (with or without template), check condition (If, Otherwise if,
  Otherwise), wait (timeout and wait condition), start child workflow, perform action, custom workflow activity, stop
  workflow; anything else becomes an unknown step with the reason.
- Values: literals, columns of the primary or a related record, text templates, first non-null, date and number operations,
  durations, current time, outputs of earlier steps, party lists.
- `WorkflowModel` and `WorkflowTrigger`, with `WorkflowTrigger.FromColumns` to read the trigger columns of the `workflow` table.

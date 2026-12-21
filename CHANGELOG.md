# Changelog

All notable changes to the NuGet package `HamzaBarrak.Xrm.Workflow.Core` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions are dated (`1.yyyy.M.d`).

## [Unreleased]

## [1.2026.12.21] - 2026-12-21

First version. The parser and the model are extracted with their history from Dataverse Workflow Migrator 1.2026.12.20.

### Added

- `WorkflowXamlParser.Parse`: reads the XAML of a classic workflow into steps; never executes it, never throws.
- Steps: create, update, assign, change status, send e-mail (with or without template), check condition (If, Otherwise if,
  Otherwise), wait (timeout and wait condition), start child workflow, perform action, custom workflow activity, stop
  workflow; anything else becomes an unknown step with the reason.
- Values: literals, columns of the primary or a related record, text templates, first non-null, date and number operations,
  durations, current time, outputs of earlier steps, party lists.
- `WorkflowModel` and `WorkflowTrigger`, with `WorkflowTrigger.FromColumns` to read the trigger columns of the `workflow`
  table.
- `ValueEvaluator` (namespace `Xrm.Workflow.Core.Evaluation`): computes a value of the workflow for the record it runs on,
  with column values given by the caller through `IRecordValueSource`. `Evaluate` for any value, `EvaluateInput` for an
  input of a custom workflow activity step (an input left empty gives `NotSet`). Whatever cannot be computed locally is
  reported (`InputRequired` with an `EvaluationReason` and a message), never guessed: outputs of earlier steps, records
  created by earlier steps, empty operands, division by zero, and operators not confirmed in the classic designer. The only
  date operation computed is a date plus a duration (`Add` with an `XrmTimeSpan`); `AddDays`, `Subtract` on dates and the
  other date operators are reported.
- `EvaluatedValue`, `ValueKind`, `RecordId`, `EvaluationOptions` (execution time, format provider).
- XML documentation of the whole public API, in the package.

[Unreleased]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.2026.12.21...HEAD
[1.2026.12.21]: https://github.com/HamzaBARRAK/XrmWorkflowCore/releases/tag/v1.2026.12.21

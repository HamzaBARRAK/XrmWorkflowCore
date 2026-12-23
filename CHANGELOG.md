# Changelog

All notable changes to the NuGet package `HamzaBarrak.Xrm.Workflow.Core` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions are dated (`1.yyyy.M.d`).

## [Unreleased]

## [1.2026.12.25] - 2026-12-25

No change to the API or to the behaviour: the code is the one of 1.2026.12.24. The version number follows the one of
Dataverse Workflow Migrator 1.2026.12.25. Package validation now compares with 1.2026.12.24.

## [1.2026.12.24] - 2026-12-24

Reads business rules and calculated column definitions, keeps every branch of a wait, and fixes the date of a wait that
contains another wait. Nothing of 1.2026.12.23 changes or disappears: `dotnet pack` checks it against the published
package (package validation, baseline 1.2026.12.23).

### Added

- `SetFieldValueStep`: the business rule actions "Set field value" (`SetAttributeValue`) and "Set default value"
  (`SetDefaultValue`), one step per action, in the branch where it is placed. It gives the record and its table, the
  columns set (from the `Attribute` or `AttributeName` argument, or from the columns set just before the action, the way
  the designer writes it), whether it is a default value, and the value when the definition gives it.
- `ImplicitUpdateStep`: columns set on the primary record that no step saves after them (no "Update record", "Set field
  value" or "Set default value" in the same branch), as in business rules and calculated column definitions. The step is
  placed at the end of the branch where the columns are set.
- `XamlParseResult.FieldsRead`: every column the definition reads, whether a step uses it or not. For a calculated column
  definition, these are the columns it is computed from.
- `WaitStep.OtherBranches`: the branches of a wait after the first one, with their condition and their steps. Their steps
  are now part of `Step.Children` and `WorkflowModel.AllSteps`.
- `corpus/synthetic`: `syn-08` to `syn-13` (business rules, calculated column, wait with two branches).

### Fixed

- A wait until a date column of the record ("2 minutes after created on") whose steps contain another wait was read with
  the date of the inner wait ("1 day after now"): the parser took the first timeout written in the XAML, which is the one
  of the inner wait. Each wait now reads its own timeout, and the column (`createdon`) is one of its `Fields`. Seen on the
  reference workflow WMREF-11.

### Unchanged

- The complexity analysis (rules version 1, same weights and thresholds): the verdicts of the reference workflows do not
  change. Business rule steps (`SetFieldValueStep`, `ImplicitUpdateStep`) are not scored, since the analysis is for
  classic workflows. The steps of the other branches of a wait are now counted, as the steps of any branch.
- None of these shapes occurs in the classic workflows of the corpus (14 reference workflows and `syn-01` to `syn-07`):
  their steps read as before, apart from the fixed wait date.

## [1.2026.12.23] - 2026-12-23

Adds the complexity analysis of Dataverse Workflow Migrator, so that every tool gives the same verdict. Nothing of
1.2026.12.21 changes or disappears: `dotnet pack` now checks it against the published package (package validation).

### Added

- `ComplexityAnalyzer` (namespace `Xrm.Workflow.Core.Analysis`): `Analyze` scores a workflow and gives its level
  (`ComplexityLevel`: Simple, Medium, Complex, Redesign) with the score lines (`ScoreItem`); `Assess` adds the
  recommended target (`RecommendedTarget`: CloudFlow, ChildFlow, InstantFlow, Plugin, Redesign, Deactivate), its
  `TargetReason`, the indicative effort in days and the `AnalysisVersion`, in a `WorkflowAssessment`. Offline: from the
  model only, and an optional run history.
- `AnalysisSettings`: weights, thresholds, effort per level and period of the history, with the defaults of the migrator.
- `WorkflowUsage`: run history given by the caller, `Known`, `Truncated`, `Purged` or `Unknown`. Only a known history
  with no run leads to Deactivate; real-time workflows always have an unknown history.
- `AnalysisReason` and `ReasonCodes`: every reason of a verdict has a stable code (`custom_activity`, `wait_condition`,
  `child_workflow`, `target_on_demand_only`…), a value (activity class, child workflow id, lookup column, template id),
  the step it comes from and an English message. Codes never change from one version to the next.
- `AnalysisVersion`: package version, rules version and settings of an analysis, with a `Fingerprint` to detect a change
  of analysis between two audits.
- `WorkflowModel.FromXaml`: parses the XAML and builds the model in one call.
- `WorkflowModel.ChildWorkflowIds`: the child workflows a workflow starts, so callers can compose the chains. The effort
  of a workflow never includes the one of its children.
- `corpus/reference`: 14 WMREF reference workflows read from a test environment, anonymized, with their metadata; the
  tests check that they get the verdicts of Dataverse Workflow Migrator 1.2026.12.21.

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

[Unreleased]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.2026.12.25...HEAD
[1.2026.12.25]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.2026.12.24...v1.2026.12.25
[1.2026.12.24]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.2026.12.23...v1.2026.12.24
[1.2026.12.23]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.2026.12.21...v1.2026.12.23
[1.2026.12.21]: https://github.com/HamzaBARRAK/XrmWorkflowCore/releases/tag/v1.2026.12.21

# Changelog

All notable changes to the NuGet package `HamzaBarrak.Xrm.Workflow.Core` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0]

First version, extracted with its history from Dataverse Workflow Migrator 1.2026.12.20.

### Added

- `WorkflowXamlParser.Parse`: reads the XAML of a classic workflow into steps; never executes it, never throws.
- Steps: create, update, assign, change status, send e-mail (with or without template), check condition (If, Otherwise if,
  Otherwise), wait (timeout and wait condition), start child workflow, perform action, custom workflow activity, stop
  workflow; anything else becomes an unknown step with the reason.
- Values: literals, columns of the primary or a related record, text templates, first non-null, date and number operations,
  durations, current time, outputs of earlier steps, party lists.
- `WorkflowModel` and `WorkflowTrigger`, with `WorkflowTrigger.FromColumns` to read the trigger columns of the `workflow`
  table.
- XML documentation of the whole public API, in the package.

[Unreleased]: https://github.com/HamzaBARRAK/XrmWorkflowCore/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/HamzaBARRAK/XrmWorkflowCore/releases/tag/v1.0.0

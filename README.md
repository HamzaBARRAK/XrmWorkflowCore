# Xrm.Workflow.Core

[![CI](https://github.com/HamzaBARRAK/XrmWorkflowCore/actions/workflows/ci.yml/badge.svg)](https://github.com/HamzaBARRAK/XrmWorkflowCore/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/HamzaBarrak.Xrm.Workflow.Core.svg)](https://www.nuget.org/packages/HamzaBarrak.Xrm.Workflow.Core)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Reads the XAML of **classic Dataverse (Dynamics 365) workflows** into a neutral, typed model: steps, conditions, values,
waits, e-mails, child workflows, actions and custom workflow activities, and **evaluates their values** for a given record.

- **Never executes anything**: the XAML is loaded as XML and read; no Windows Workflow Foundation, no Dataverse SDK.
- **Never throws**: an activity it does not recognise becomes an `UnknownStep` with the reason; invalid XAML gives a
  result with an `Error` and no steps.
- **No dependency**: `netstandard2.0`, runs on .NET Framework 4.6.2+ (XrmToolBox tools, plug-ins) and on .NET 6+.
- Activities are matched on their class name, so the 5.0.0.0 and 9.0.0.0 versions of the Microsoft workflow assemblies
  read the same.

It is shared by several tools, starting with [Dataverse Workflow Migrator](https://github.com/HamzaBARRAK/DataverseWorkflowMigrator),
an XrmToolBox tool that audits classic workflows and converts them to Power Automate cloud flows. It is tested on synthetic
workflows written in the shape of the XAML produced by the classic designer, which was checked on a trial environment.

## Install

```
dotnet add package HamzaBarrak.Xrm.Workflow.Core
```

## Usage

The XAML is the `xaml` column of the `workflow` table; the primary table is its `primaryentity` column.

```csharp
using Xrm.Workflow.Core.Model;
using Xrm.Workflow.Core.Parsing;

XamlParseResult result = WorkflowXamlParser.Parse(xaml, primaryEntity: "account");
if (result.Error != null)
{
    Console.WriteLine("Not readable: " + result.Error);
    return;
}

// Optional: the whole workflow, with its context read from the other columns of the workflow table.
var workflow = new WorkflowModel(
    id: workflowId,
    name: "Account follow-up",
    primaryEntity: "account",
    mode: WorkflowMode.Background,
    scope: WorkflowScope.Organization,
    runAs: WorkflowRunAs.Owner,
    trigger: WorkflowTrigger.FromColumns(triggerOnCreate: true, triggerOnDelete: false, triggerOnUpdateAttributeList: "telephone1"),
    steps: result.Steps);

// Every step, depth first, in designer order.
foreach (Step step in workflow.AllSteps)
{
    Console.WriteLine($"{step.Kind,-22} {step.Summary}");

    switch (step)
    {
        case UpdateStep update:
            foreach (FieldAssignment assignment in update.Assignments)
                Console.WriteLine($"    {assignment.Attribute} = {assignment.Value}");
            break;
        case CustomActivityStep custom:
            Console.WriteLine($"    custom activity {custom.TypeName} ({custom.AssemblyName})");
            break;
        case UnknownStep unknown:
            Console.WriteLine($"    not recognised: {unknown.Activity}, {unknown.Reason}");
            break;
    }
}
```

### Evaluating a value

`ValueEvaluator` computes a value of the workflow for the record it runs on, for example the inputs of a custom workflow
activity run alone. The column values come from your own `IRecordValueSource`: the library never calls Dataverse.

```csharp
using Xrm.Workflow.Core.Evaluation;
using Xrm.Workflow.Core.Model;

// Reads the columns of the primary record and of the records reached through its lookups, for example from an
// Entity retrieved with the Dataverse SDK.
sealed class AccountValues : IRecordValueSource
{
    public EvaluatedValue? GetValue(RecordReference record, string attribute)
    {
        if (record.Kind == RecordKind.Primary && attribute == "revenue") return EvaluatedValue.FromMoney(1250000m);
        if (record.Kind == RecordKind.Primary && attribute == "numberofemployees") return EvaluatedValue.FromInteger(42);
        return null; // not readable: the evaluator asks for the value
    }
}

var options = new EvaluationOptions { Now = DateTime.UtcNow };
foreach (var step in workflow.AllSteps.OfType<CustomActivityStep>())
{
    foreach (var input in step.Inputs)
    {
        EvaluationResult evaluation = ValueEvaluator.EvaluateInput(step, input.Key, new AccountValues(), options);
        switch (evaluation.Status)
        {
            case EvaluationStatus.Complete:
                Console.WriteLine($"{input.Key} = {evaluation.Value!.DisplayText} ({evaluation.Value.Kind})");
                break;
            case EvaluationStatus.NotSet:
                Console.WriteLine($"{input.Key}: left empty, use the default value of the activity");
                break;
            case EvaluationStatus.InputRequired:
                Console.WriteLine($"{input.Key}: type the value ({evaluation.Reason}: {evaluation.Message})");
                break;
        }
    }
}
```

What is computed: literals (read with the invariant culture), columns of the primary and related records, texts with
dynamic parts (labels of choices and names of lookups, as the workflow engine does), default values (first non-null),
the execution time, party lists, `Add`, `Subtract`, `Multiply` and `Divide` on numbers, and a date plus a duration
("N days after", calendar arithmetic). What is reported instead of guessed (`InputRequired` with a reason and a message):
outputs of earlier steps, columns of records created by earlier steps, operations with an empty operand, division by zero,
and any operator or date operation not confirmed in the classic designer. `EvaluatedValue.TryConvert` converts a value
to the type of the activity argument.

## Model

| Type | What it holds |
|---|---|
| `WorkflowModel` | Id, name, primary table, mode (background / real-time), scope, run-as, trigger and steps; `AllSteps` walks the tree. |
| `WorkflowTrigger` | Create, Update (with the watched columns), Delete, on demand, child; stages. `FromColumns` reads the `workflow` columns. |
| `Step` | Base of every step: designer id (`UpdateStep3`), description, `Kind`, `Summary`, `Children`, `Fields` (columns read). |
| `CreateStep`, `UpdateStep` | Table or record, and the columns set (`FieldAssignment`). |
| `AssignStep`, `SetStateStep` | Record and new owner; record and state / status. |
| `SendEmailStep` | E-mail columns (to, cc, subject, body…), or the template used. |
| `ConditionStep` | Branches (`ConditionBranch`): If, Otherwise if, Otherwise. |
| `WaitStep` | Timeout (`Until`) or wait condition (`Condition`), with the steps run after it. |
| `ChildWorkflowStep` | Child workflow id and the record it runs on. |
| `ActionStep` | Perform action: message, bound table, inputs and outputs. |
| `CustomActivityStep` | Custom workflow activity: class, assembly, inputs and outputs. |
| `StopStep` | Stop workflow, succeeded or canceled, with its message. |
| `UnknownStep` | Anything not recognised, with the reason. |
| `ConditionExpression` | `ComparisonCondition`, `LogicalCondition` (and / or), `UnknownCondition`. |
| `ValueExpression` | `LiteralValue`, `FieldValue` (column of the primary or a related record), `TextTemplate`, `FirstNonNullValue`, `OperationValue`, `DurationValue`, `CurrentTimeValue`, `StepOutputValue`, `PartyListValue`, `UnknownValue`. |
| `RecordReference` | The primary record, a related record (lookup) or a record created by an earlier step. |
| `ValueEvaluator` | `Evaluate` (any value) and `EvaluateInput` (an input of a custom activity step) give an `EvaluationResult`: `Complete` with an `EvaluatedValue`, `InputRequired` with an `EvaluationReason` and a message, or `NotSet`. |
| `EvaluatedValue` | Kind (`ValueKind`), CLR value (`RecordId` for a lookup), `DisplayText`, `TryConvert`. |
| `IRecordValueSource` | Implemented by the caller: column values of the primary and related records. |

The activities and argument shapes recognised, and how each one was checked, are listed in
[docs/xaml-activities.md](docs/xaml-activities.md).

## Supported .NET targets

The package targets **.NET Standard 2.0** only and has no dependency. It runs on:

| Runtime | Versions | Typical host |
|---|---|---|
| .NET Framework | 4.6.2 and later (tested on 4.8) | XrmToolBox tools, Dataverse plug-ins and custom workflow activities, console tools |
| .NET | 6 and later (tested on 10) | command-line tools, Azure Functions, services |

The tests run on .NET Framework 4.8 and .NET 10 in the CI.

## Known limitations

- **Classic workflows only** (category 0 of the `workflow` table). Dialogs, business rules, actions definitions and
  business process flows are not read.
- **The XAML is not the whole workflow**: the trigger, mode, scope and run-as come from other columns of the `workflow`
  table; pass them to `WorkflowModel` and `WorkflowTrigger.FromColumns`.
- **No metadata**: table and column names are read as written in the XAML; the parser does not check that they exist or
  know their types.
- **Designer shapes only**: workflows made in the classic designer are covered. XAML edited by hand or produced by other
  tools may use shapes not listed in [docs/xaml-activities.md](docs/xaml-activities.md); each one becomes an
  `UnknownStep`, `UnknownCondition` or `UnknownValue` with its reason, never an exception.
- **Custom workflow activities are opaque**: their class, assembly, inputs and outputs are read, not what they do.
- **Nothing is executed**: the workflow is never run. `ValueEvaluator` computes values only, never conditions, and
  never runs earlier steps; date operators are limited to the shape confirmed in the designer (a date plus a duration).

## Using it inside an XrmToolBox tool

XrmToolBox loads every tool in the same process. If two tools ship different versions of `Xrm.Workflow.Core.dll`, the first
one loaded wins and the other tool may fail. Merge the library into the tool's own DLL: its types then belong to the tool's
assembly and cannot clash with another copy. Internalizing them keeps the tool's public surface small. For example with [ILRepack](https://github.com/gluck/il-repack) (Apache 2.0) as a build step:

```
ILRepack.exe /internalizeassembly:Xrm.Workflow.Core /out:Merged\MyTool.dll MyTool.dll Xrm.Workflow.Core.dll
```

Dataverse Workflow Migrator does this in the `MergeLibraries` target of its plugin project.

## Repository

```
src/Xrm.Workflow.Core/          netstandard2.0   parser (Parsing), model (Model) and value evaluator (Evaluation)
tests/Xrm.Workflow.Core.Tests/  net48 + net10.0  tests on the synthetic corpus, on both runtimes
corpus/synthetic/               hand-written workflow XAML (never exported from an environment)
docs/xaml-activities.md         activities and arguments recognised, and how they were checked
build/Pack.ps1                  build, test and pack in artifacts\
```

Requirements: Windows, the .NET SDK 10.0.405 or later (see `global.json`) and the .NET Framework 4.8 developer pack.

```powershell
dotnet build Xrm.Workflow.Core.sln -c Release
dotnet test --solution Xrm.Workflow.Core.sln -c Release
./build/Pack.ps1
```

See [CONTRIBUTING.md](CONTRIBUTING.md).

## Versioning

Dated versions (`1.yyyy.M.d`), as the other packages of the author. The public API only grows; any change that breaks it
is announced in [CHANGELOG.md](CHANGELOG.md).

## Licence

[MIT](LICENSE). Copyright © 2026 Hamza BARRAK.

# Synthetic workflow XAML (generated, not exported)

**Every file in this folder is synthetic.** None was exported from a Dataverse environment and none comes from a customer.

They were written by hand following the structure of XAML produced by the classic workflow designer. They are used **only** by the tests (`tests/Xrm.Workflow.Core.Tests`: parser, evaluator and analysis) to cover combinations, nesting, edge cases and the `5.0.0.0` assembly versions. They are never imported into an environment.

Their structure follows the XAML of Microsoft workflows read in a trial environment (see `docs/xaml-activities.md`). The business rule and calculated column files (`syn-08` to `syn-12`) and the wait with two branches (`syn-13`) follow shapes not yet seen on an environment.

| File | Covers |
| --- | --- |
| `syn-01-update-create.xaml` | Update of the primary record (text with dynamic part, Boolean, choice), Create with lookup to the primary record and "Add days" on the execution time, update of a related record |
| `syn-02-conditions.xaml` | If / Otherwise if / Otherwise, And condition, null test, Assign to a team, Change status, Stop workflow (canceled with a message), nested condition |
| `syn-03-waits-custom-v5.xaml` | `5.0.0.0` assemblies, wait (timeout), wait condition, custom workflow activity with inputs and outputs, output reused in an update, child workflow, send e-mail, unknown activity |
| `syn-04-invalid.xaml` | Not well-formed XML (the parser must return an error, never throw) |
| `syn-05-action-text-add.xaml` | Text joined with `Add`, lookup in `SelectFirstNonNull`, `ConvertCrmXrmTypes`, "Perform action" (`InvokeSdkMessageActivity`) with an output reused in a condition. Structure checked against Microsoft workflows of a trial environment |
| `syn-06-waits-email-child.xaml` | Wait for a duration, wait until a date column plus an offset, e-mail with a fixed sender and a lookup recipient, child workflow (shapes read in a trial environment) |
| `syn-07-assign-template.xaml` | Assign record to a fixed user and Send e-mail from a template, in the shape of two workflows made in the designer of a trial environment |
| `syn-08-br-set-value-and-default.xaml` | Business rule: "Set field value" and "Set default value" with an `Attribute` argument, in the Then and Else branches |
| `syn-09-br-set-entity-property-then-set-value.xaml` | Business rule: `SetEntityProperty` with a known value then `SetAttributeValue` without `Attribute`; a column set without any action in the Else branch |
| `syn-10-br-set-entity-property-without-update.xaml` | Business rule: columns of the primary record set without "Update record", in both branches |
| `syn-11-br-attribute-name-and-other-table.xaml` | Business rule: `AttributeName` argument, `Like` operator, a column of another table, a default value without `Entity` |
| `syn-12-calculated-column.xaml` | Calculated column definition: columns read on the record and on its parent account, the column computed |
| `syn-13-wait-several-branches.xaml` | Wait condition with an `In` operator and a second branch: update of a related record, update of the primary record |

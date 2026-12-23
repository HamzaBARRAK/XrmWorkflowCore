using System;
using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>
    /// A step of a classic workflow, as shown in the designer. <see cref="Id"/> is the designer name ("UpdateStep3"),
    /// <see cref="Description"/> the text typed by the maker after it.
    /// </summary>
    public abstract class Step
    {
        /// <summary>Creates a step; a blank <paramref name="description"/> is stored as null, any other is trimmed.</summary>
        protected Step(string id, string? description)
        {
            Id = id;
            Description = string.IsNullOrWhiteSpace(description) ? null : description!.Trim();
        }

        /// <summary>Designer name of the step ("UpdateStep3"), unique in the workflow.</summary>
        public string Id { get; }
        /// <summary>Text typed by the maker after the step name; null when none.</summary>
        public string? Description { get; }

        /// <summary>Short name of the kind of step, for display and reports.</summary>
        public abstract string Kind { get; }

        /// <summary>Steps nested in this one (condition branches, steps after a wait).</summary>
        public virtual IEnumerable<Step> Children => Enumerable.Empty<Step>();

        /// <summary>Dynamic values read by this step itself (not by its children).</summary>
        public virtual IEnumerable<FieldValue> Fields => Enumerable.Empty<FieldValue>();

        /// <summary>One line summary of what the step does.</summary>
        public abstract string Summary { get; }

        /// <inheritdoc />
        public override string ToString() => Id + (Description == null ? string.Empty : ": " + Description);
    }

    /// <summary>A column set by a Create, Update, Send email, Set field value or Set default value step.</summary>
    public sealed class FieldAssignment
    {
        /// <summary>Creates the assignment of <paramref name="value"/> to the column <paramref name="attribute"/>.</summary>
        public FieldAssignment(string attribute, ValueExpression value)
        {
            Attribute = attribute;
            Value = value;
        }

        /// <summary>Logical name of the column set.</summary>
        public string Attribute { get; }
        /// <summary>Value written to the column.</summary>
        public ValueExpression Value { get; }

        /// <inheritdoc />
        public override string ToString() => Attribute + " = " + Value;
    }

    /// <summary>"Create record": creates a record of <see cref="Entity"/> with the given column values.</summary>
    public sealed class CreateStep : Step
    {
        /// <summary>Creates a Create record step for the table <paramref name="entity"/>.</summary>
        public CreateStep(string id, string? description, string entity, IEnumerable<FieldAssignment> fields) : base(id, description)
        {
            Entity = entity;
            Assignments = fields.ToList();
        }

        /// <summary>Logical name of the table of the created record.</summary>
        public string Entity { get; }
        /// <summary>Columns set on the new record.</summary>
        public IReadOnlyList<FieldAssignment> Assignments { get; }
        /// <inheritdoc />
        public override string Kind => "Create record";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Assignments.SelectMany(a => a.Value.Fields);
        /// <inheritdoc />
        public override string Summary => "Create " + Entity + " (" + Assignments.Count + " columns)";
    }

    /// <summary>"Update record": sets columns of the primary record, a related record or a record created by an earlier step.</summary>
    public sealed class UpdateStep : Step
    {
        /// <summary>Creates an Update record step on <paramref name="record"/>.</summary>
        public UpdateStep(string id, string? description, RecordReference record, IEnumerable<FieldAssignment> fields) : base(id, description)
        {
            Record = record;
            Assignments = fields.ToList();
        }

        /// <summary>Record updated.</summary>
        public RecordReference Record { get; }
        /// <summary>Columns set on the record.</summary>
        public IReadOnlyList<FieldAssignment> Assignments { get; }
        /// <inheritdoc />
        public override string Kind => "Update record";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Assignments.SelectMany(a => a.Value.Fields);
        /// <inheritdoc />
        public override string Summary => "Update " + Record + " (" + string.Join(", ", Assignments.Select(a => a.Attribute)) + ")";
    }

    /// <summary>"Assign record": changes the owner (user or team) of a record.</summary>
    public sealed class AssignStep : Step
    {
        /// <summary>Creates an Assign record step giving <paramref name="record"/> to <paramref name="owner"/>.</summary>
        public AssignStep(string id, string? description, RecordReference record, ValueExpression owner) : base(id, description)
        {
            Record = record;
            Owner = owner;
        }

        /// <summary>Record assigned.</summary>
        public RecordReference Record { get; }
        /// <summary>New owner: a user or team literal, or a dynamic value.</summary>
        public ValueExpression Owner { get; }
        /// <inheritdoc />
        public override string Kind => "Assign record";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Owner.Fields;
        /// <inheritdoc />
        public override string Summary => "Assign " + Record + " to " + Owner;
    }

    /// <summary>"Change status": sets the state (<c>statecode</c>) and status reason (<c>statuscode</c>) of a record.</summary>
    public sealed class SetStateStep : Step
    {
        /// <summary>Creates a Change status step on <paramref name="record"/>.</summary>
        public SetStateStep(string id, string? description, RecordReference record, int? state, int? status) : base(id, description)
        {
            Record = record;
            State = state;
            Status = status;
        }

        /// <summary>Record whose status changes.</summary>
        public RecordReference Record { get; }
        /// <summary>New <c>statecode</c> value; null when it could not be read.</summary>
        public int? State { get; }
        /// <summary>New <c>statuscode</c> value; null when it could not be read.</summary>
        public int? Status { get; }
        /// <inheritdoc />
        public override string Kind => "Change status";
        /// <inheritdoc />
        public override string Summary => "Set " + Record + " to state " + State + ", status " + Status;
    }

    /// <summary>"Send e-mail": sends an e-mail, either written in the step or built from an e-mail template.</summary>
    public sealed class SendEmailStep : Step
    {
        /// <summary>Creates a Send e-mail step.</summary>
        public SendEmailStep(string id, string? description, IEnumerable<FieldAssignment> fields, bool usesTemplate, Guid? templateId)
            : base(id, description)
        {
            Assignments = fields.ToList();
            UsesTemplate = usesTemplate;
            TemplateId = templateId;
        }

        /// <summary>Columns of the e-mail (subject, description, to, from…).</summary>
        public IReadOnlyList<FieldAssignment> Assignments { get; }
        /// <summary>True when the e-mail is built from an e-mail template.</summary>
        public bool UsesTemplate { get; }
        /// <summary>Id of the e-mail template, when <see cref="UsesTemplate"/> is true and the id could be read.</summary>
        public Guid? TemplateId { get; }
        /// <inheritdoc />
        public override string Kind => UsesTemplate ? "Send e-mail (template)" : "Send e-mail";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Assignments.SelectMany(a => a.Value.Fields);
        /// <inheritdoc />
        public override string Summary => UsesTemplate ? "Send an e-mail from template " + TemplateId : "Send an e-mail (" + Assignments.Count + " columns)";
    }

    /// <summary>One branch of a condition: If, Otherwise if (with a condition) or Otherwise (no condition).</summary>
    public sealed class ConditionBranch
    {
        /// <summary>Creates a branch running <paramref name="steps"/> when <paramref name="condition"/> is true (always, when null).</summary>
        public ConditionBranch(ConditionExpression? condition, IEnumerable<Step> steps)
        {
            Condition = condition;
            Steps = steps.ToList();
        }

        /// <summary>Null for the final Otherwise branch.</summary>
        public ConditionExpression? Condition { get; }
        /// <summary>Steps run when the branch is taken.</summary>
        public IReadOnlyList<Step> Steps { get; }
    }

    /// <summary>"Check condition": an If, its Otherwise if branches and an optional Otherwise, in designer order.</summary>
    public sealed class ConditionStep : Step
    {
        /// <summary>Creates a Check condition step from its branches.</summary>
        public ConditionStep(string id, string? description, IEnumerable<ConditionBranch> branches) : base(id, description)
        {
            Branches = branches.ToList();
        }

        /// <summary>Branches in evaluation order; the first whose condition is true is taken.</summary>
        public IReadOnlyList<ConditionBranch> Branches { get; }
        /// <inheritdoc />
        public override string Kind => "Check condition";
        /// <inheritdoc />
        public override IEnumerable<Step> Children => Branches.SelectMany(b => b.Steps);
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Branches.Where(b => b.Condition != null).SelectMany(b => b.Condition!.Fields);
        /// <inheritdoc />
        public override string Summary => "If " + string.Join(" / else if ", Branches.Where(b => b.Condition != null).Select(b => b.Condition))
            + (Branches.Any(b => b.Condition == null) ? " / otherwise" : string.Empty);
    }

    /// <summary>A wait: until a date (timeout) or until a condition becomes true (wait condition).</summary>
    public sealed class WaitStep : Step
    {
        /// <summary>Creates a wait on <paramref name="condition"/> or until the date <paramref name="until"/>, followed by <paramref name="steps"/>.</summary>
        public WaitStep(string id, string? description, ConditionExpression? condition, ValueExpression? until, IEnumerable<Step> steps)
            : this(id, description, condition, until, steps, Enumerable.Empty<ConditionBranch>())
        {
        }

        /// <summary>
        /// Creates a wait whose first branch is <paramref name="condition"/> (or the date <paramref name="until"/>) followed by
        /// <paramref name="steps"/>, and whose other branches are <paramref name="otherBranches"/>.
        /// </summary>
        public WaitStep(
            string id,
            string? description,
            ConditionExpression? condition,
            ValueExpression? until,
            IEnumerable<Step> steps,
            IEnumerable<ConditionBranch> otherBranches)
            : base(id, description)
        {
            Condition = condition;
            Until = until;
            Steps = steps.ToList();
            OtherBranches = otherBranches.ToList();
        }

        /// <summary>Condition waited for; null for a pure timeout.</summary>
        public ConditionExpression? Condition { get; }

        /// <summary>Date waited for (timeout); null for a pure wait condition.</summary>
        public ValueExpression? Until { get; }

        /// <summary>Steps run once the wait ends (the first branch).</summary>
        public IReadOnlyList<Step> Steps { get; }

        /// <summary>
        /// Branches of the wait after the first one, in designer order, each with its condition (null for an Otherwise) and its
        /// steps; empty for a wait with one branch.
        /// </summary>
        public IReadOnlyList<ConditionBranch> OtherBranches { get; }

        /// <summary>True for a timeout (wait until a date), false for a wait condition.</summary>
        public bool IsTimeout => Until != null && Condition == null;
        /// <inheritdoc />
        public override string Kind => IsTimeout ? "Wait (timeout)" : "Wait condition";
        /// <inheritdoc />
        public override IEnumerable<Step> Children => Steps.Concat(OtherBranches.SelectMany(b => b.Steps));
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => (Condition?.Fields ?? Enumerable.Empty<FieldValue>()).Concat(Until?.Fields ?? Enumerable.Empty<FieldValue>());
        /// <inheritdoc />
        public override string Summary => IsTimeout ? "Wait until " + Until : "Wait until " + (Condition?.ToString() ?? "?");
    }

    /// <summary>"Start child workflow": starts another on-demand or child workflow on a record.</summary>
    public sealed class ChildWorkflowStep : Step
    {
        /// <summary>Creates a Start child workflow step; without <paramref name="record"/>, the child runs on the primary record.</summary>
        public ChildWorkflowStep(string id, string? description, Guid? workflowId, string? entity, RecordReference? record = null) : base(id, description)
        {
            WorkflowId = workflowId;
            Entity = entity;
            Record = record ?? RecordReference.Primary(entity);
        }

        /// <summary>Id of the child workflow; null when it could not be read.</summary>
        public Guid? WorkflowId { get; }
        /// <summary>Logical name of the table the child workflow runs on.</summary>
        public string? Entity { get; }

        /// <summary>Record the child workflow runs on: the primary record or a related one.</summary>
        public RecordReference Record { get; }
        /// <inheritdoc />
        public override string Kind => "Start child workflow";
        /// <inheritdoc />
        public override string Summary => "Start child workflow " + WorkflowId + " on " + Entity;
    }

    /// <summary>"Stop workflow": ends the workflow with the status Succeeded or Canceled.</summary>
    public sealed class StopStep : Step
    {
        /// <summary>Creates a Stop workflow step.</summary>
        public StopStep(string id, string? description, bool canceled, ValueExpression? message) : base(id, description)
        {
            Canceled = canceled;
            Message = message;
        }

        /// <summary>True for "Stop workflow: Canceled", false for "Succeeded".</summary>
        public bool Canceled { get; }
        /// <summary>Status message written with the stop; null when none.</summary>
        public ValueExpression? Message { get; }
        /// <inheritdoc />
        public override string Kind => "Stop workflow";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Message?.Fields ?? Enumerable.Empty<FieldValue>();
        /// <inheritdoc />
        public override string Summary => "Stop workflow (" + (Canceled ? "canceled" : "succeeded") + ")" + (Message == null ? string.Empty : ": " + Message);
    }

    /// <summary>A step that runs a custom workflow activity (a <c>CodeActivity</c> class registered in a plug-in assembly).</summary>
    public sealed class CustomActivityStep : Step
    {
        /// <summary>Creates a custom workflow activity step.</summary>
        public CustomActivityStep(
            string id,
            string? description,
            string typeName,
            string? assemblyName,
            IEnumerable<KeyValuePair<string, ValueExpression>> inputs,
            IEnumerable<string> outputs)
            : base(id, description)
        {
            TypeName = typeName;
            AssemblyName = assemblyName;
            Inputs = inputs.ToList();
            Outputs = outputs.ToList();
        }

        /// <summary>Full name of the activity class (WMRef.Activities.CalculateDiscount).</summary>
        public string TypeName { get; }
        /// <summary>Name of the plug-in assembly holding the activity, when known.</summary>
        public string? AssemblyName { get; }
        /// <summary>Input arguments of the activity, by name, with the value given in the step.</summary>
        public IReadOnlyList<KeyValuePair<string, ValueExpression>> Inputs { get; }
        /// <summary>Names of the output arguments of the activity; later steps read them as <see cref="StepOutputValue"/>.</summary>
        public IReadOnlyList<string> Outputs { get; }
        /// <inheritdoc />
        public override string Kind => "Custom activity";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Inputs.SelectMany(i => i.Value.Fields);
        /// <inheritdoc />
        public override string Summary => TypeName + " (in: " + string.Join(", ", Inputs.Select(i => i.Key)) + "; out: " + string.Join(", ", Outputs) + ")";
    }

    /// <summary>"Perform action": a Dataverse message (action or Custom API), bound to a table or not.</summary>
    public sealed class ActionStep : Step
    {
        /// <summary>Creates a Perform action step; an empty <paramref name="entity"/> means a global action.</summary>
        public ActionStep(
            string id,
            string? description,
            string messageName,
            string? entity,
            IEnumerable<KeyValuePair<string, ValueExpression>> inputs,
            IEnumerable<string> outputs)
            : base(id, description)
        {
            MessageName = messageName;
            Entity = string.IsNullOrEmpty(entity) ? null : entity;
            Inputs = inputs.ToList();
            Outputs = outputs.ToList();
        }

        /// <summary>Name of the Dataverse message (unique name of the action or Custom API).</summary>
        public string MessageName { get; }

        /// <summary>Table the action is bound to; null for a global action.</summary>
        public string? Entity { get; }
        /// <summary>Request parameters of the message, by name, with the value given in the step.</summary>
        public IReadOnlyList<KeyValuePair<string, ValueExpression>> Inputs { get; }
        /// <summary>Names of the response parameters of the message; later steps read them as <see cref="StepOutputValue"/>.</summary>
        public IReadOnlyList<string> Outputs { get; }
        /// <inheritdoc />
        public override string Kind => "Perform action";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Inputs.SelectMany(i => i.Value.Fields);
        /// <inheritdoc />
        public override string Summary => MessageName + (Entity == null ? string.Empty : " on " + Entity)
            + " (in: " + string.Join(", ", Inputs.Select(i => i.Key)) + "; out: " + string.Join(", ", Outputs) + ")";
    }

    /// <summary>
    /// Business rule "Set field value" (<c>SetAttributeValue</c>) or "Set default value" (<c>SetDefaultValue</c>): sets
    /// columns of a record of the form. Only found in business rules.
    /// </summary>
    public sealed class SetFieldValueStep : Step
    {
        /// <summary>Creates the step setting <paramref name="fields"/> on <paramref name="record"/>, as default values when <paramref name="isDefaultValue"/> is true.</summary>
        public SetFieldValueStep(string id, string? description, RecordReference record, IEnumerable<FieldAssignment> fields, bool isDefaultValue)
            : base(id, description)
        {
            Record = record;
            Assignments = fields.ToList();
            IsDefaultValue = isDefaultValue;
        }

        /// <summary>Record whose columns are set; its <see cref="RecordReference.Entity"/> is the table of the activity.</summary>
        public RecordReference Record { get; }
        /// <summary>Columns set, with their value; an <see cref="UnknownValue"/> when the definition does not give it.</summary>
        public IReadOnlyList<FieldAssignment> Assignments { get; }
        /// <summary>True for "Set default value", false for "Set field value".</summary>
        public bool IsDefaultValue { get; }
        /// <inheritdoc />
        public override string Kind => IsDefaultValue ? "Set default value" : "Set field value";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Assignments.SelectMany(a => a.Value.Fields);
        /// <inheritdoc />
        public override string Summary => (IsDefaultValue ? "Set the default value of " : "Set ") + Record + " (" + string.Join(", ", Assignments.Select(a => a.Attribute)) + ")";
    }

    /// <summary>
    /// Columns set on the primary record with no step saving them after: no "Update record", "Set field value" or "Set default
    /// value" in the same branch. In a business rule or a calculated column definition, the platform applies them itself. The
    /// classic designer always saves them with an "Update record", so in a classic workflow this only comes from an edited
    /// definition.
    /// </summary>
    public sealed class ImplicitUpdateStep : Step
    {
        /// <summary>Creates the step for the columns <paramref name="fields"/> left set on <paramref name="record"/>.</summary>
        public ImplicitUpdateStep(string id, string? description, RecordReference record, IEnumerable<FieldAssignment> fields) : base(id, description)
        {
            Record = record;
            Assignments = fields.ToList();
        }

        /// <summary>Record whose columns are set (the primary record).</summary>
        public RecordReference Record { get; }
        /// <summary>Columns set, in designer order, with their value.</summary>
        public IReadOnlyList<FieldAssignment> Assignments { get; }
        /// <inheritdoc />
        public override string Kind => "Columns set (no update)";
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Assignments.SelectMany(a => a.Value.Fields);
        /// <inheritdoc />
        public override string Summary => "Set " + Record + " (" + string.Join(", ", Assignments.Select(a => a.Attribute)) + ") without an update";
    }

    /// <summary>An activity the parser does not recognise. Never an error: it goes to the gap report.</summary>
    public sealed class UnknownStep : Step
    {
        /// <summary>Creates an unrecognised step for the activity <paramref name="activity"/>.</summary>
        public UnknownStep(string id, string? description, string activity, string reason) : base(id, description)
        {
            Activity = activity;
            Reason = reason;
        }

        /// <summary>Element or class name of the activity in the XAML.</summary>
        public string Activity { get; }
        /// <summary>Why the activity could not be read, for the gap report.</summary>
        public string Reason { get; }
        /// <inheritdoc />
        public override string Kind => "Unknown";
        /// <inheritdoc />
        public override string Summary => Activity + ": " + Reason;
    }
}

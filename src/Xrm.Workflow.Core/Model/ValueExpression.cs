using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>A value set by a step or compared by a condition.</summary>
    public abstract class ValueExpression
    {
        /// <summary>Dynamic values (columns of records) used by this expression, including nested ones.</summary>
        public virtual IEnumerable<FieldValue> Fields => Enumerable.Empty<FieldValue>();
    }

    /// <summary>Type of a literal, as written by the workflow designer (<c>WorkflowPropertyType</c>).</summary>
    public enum LiteralType
    {
        /// <summary>Text.</summary>
        String,
        /// <summary>Whole number.</summary>
        Integer,
        /// <summary>Decimal number.</summary>
        Decimal,
        /// <summary>Floating point number.</summary>
        Double,
        /// <summary>Currency amount (<c>Money</c>).</summary>
        Money,
        /// <summary>Two options (yes/no); <see cref="LiteralValue.Text"/> is "true" or "false".</summary>
        Boolean,
        /// <summary>Choice (<c>OptionSetValue</c>); <see cref="LiteralValue.Text"/> is the option value.</summary>
        OptionSet,
        /// <summary>Lookup to a record; <see cref="LiteralValue.Text"/> is the record id and <see cref="LiteralValue.Entity"/> its table.</summary>
        EntityReference,
        /// <summary>Date and time.</summary>
        DateTime,
        /// <summary>No value: the column is cleared.</summary>
        Null,
        /// <summary>Any other constant, such as a bare GUID or a property type name.</summary>
        Other,
    }

    /// <summary>A constant value typed in the designer.</summary>
    public sealed class LiteralValue : ValueExpression
    {
        /// <summary>Creates a literal of type <paramref name="type"/>; <paramref name="entity"/> is the table of an <see cref="LiteralType.EntityReference"/> literal.</summary>
        public LiteralValue(LiteralType type, string? text, string? entity = null)
        {
            Type = type;
            Text = text;
            Entity = entity;
        }

        /// <summary>Type of the value, which tells how to read <see cref="Text"/>.</summary>
        public LiteralType Type { get; }

        /// <summary>The value in invariant culture (option value, record id, number, text).</summary>
        public string? Text { get; }

        /// <summary>Table of an <see cref="LiteralType.EntityReference"/> literal.</summary>
        public string? Entity { get; }

        /// <inheritdoc />
        public override string ToString() => Type == LiteralType.Null ? "null" : Type == LiteralType.String ? "\"" + Text + "\"" : Text ?? string.Empty;
    }

    /// <summary>A duration typed in the designer (<c>XrmTimeSpan</c>): "1 day", "2 hours 30 minutes"…</summary>
    public sealed class DurationValue : ValueExpression
    {
        /// <summary>Creates a duration from its parts, as typed in the designer.</summary>
        public DurationValue(int years, int months, int days, int hours, int minutes)
        {
            Years = years;
            Months = months;
            Days = days;
            Hours = hours;
            Minutes = minutes;
        }

        /// <summary>Number of years.</summary>
        public int Years { get; }
        /// <summary>Number of months.</summary>
        public int Months { get; }
        /// <summary>Number of days.</summary>
        public int Days { get; }
        /// <summary>Number of hours.</summary>
        public int Hours { get; }
        /// <summary>Number of minutes.</summary>
        public int Minutes { get; }

        /// <summary>True when every part is zero.</summary>
        public bool IsZero => Years == 0 && Months == 0 && Days == 0 && Hours == 0 && Minutes == 0;

        /// <summary>Non-zero parts with the unit names of the flow function addToTime.</summary>
        public IEnumerable<KeyValuePair<string, int>> Parts =>
            new[]
            {
                new KeyValuePair<string, int>("Year", Years),
                new KeyValuePair<string, int>("Month", Months),
                new KeyValuePair<string, int>("Day", Days),
                new KeyValuePair<string, int>("Hour", Hours),
                new KeyValuePair<string, int>("Minute", Minutes),
            }.Where(p => p.Value != 0);

        /// <inheritdoc />
        public override string ToString() => IsZero ? "0 minutes" : string.Join(" ", Parts.Select(p => p.Value + " " + p.Key.ToLowerInvariant() + (p.Value == 1 ? string.Empty : "s")));
    }

    /// <summary>Recipients of an e-mail (activity party list) with several parties.</summary>
    public sealed class PartyListValue : ValueExpression
    {
        /// <summary>Creates a party list from its parties.</summary>
        public PartyListValue(IEnumerable<ValueExpression> parties)
        {
            Parties = parties.ToList();
        }

        /// <summary>The parties: records (user, contact, queue…) or e-mail addresses.</summary>
        public IReadOnlyList<ValueExpression> Parties { get; }
        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Parties.SelectMany(p => p.Fields);
        /// <inheritdoc />
        public override string ToString() => string.Join("; ", Parties);
    }

    /// <summary>A column of the primary record, of a related record or of a record created by an earlier step.</summary>
    public sealed class FieldValue : ValueExpression
    {
        /// <summary>Creates a reference to the column <paramref name="attribute"/> of <paramref name="record"/>.</summary>
        public FieldValue(RecordReference record, string attribute)
        {
            Record = record;
            Attribute = attribute;
        }

        /// <summary>Record the column is read from.</summary>
        public RecordReference Record { get; }
        /// <summary>Logical name of the column.</summary>
        public string Attribute { get; }

        /// <summary>This value itself.</summary>
        public override IEnumerable<FieldValue> Fields => new[] { this };

        /// <inheritdoc />
        public override string ToString() => Record.Kind == RecordKind.Primary ? Attribute : Record + "." + Attribute;
    }

    /// <summary>Text with dynamic parts ("Hello {firstname}").</summary>
    public sealed class TextTemplate : ValueExpression
    {
        /// <summary>Creates a text from its literal and dynamic parts, in order.</summary>
        public TextTemplate(IEnumerable<ValueExpression> parts)
        {
            Parts = parts.ToList();
        }

        /// <summary>Parts of the text in order: <see cref="LiteralValue"/> for fixed text, other values for dynamic parts.</summary>
        public IReadOnlyList<ValueExpression> Parts { get; }

        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Parts.SelectMany(p => p.Fields);

        /// <inheritdoc />
        public override string ToString() => string.Concat(Parts.Select(p => p is LiteralValue l ? l.Text : "{" + p + "}"));
    }

    /// <summary>The first value that is not null ("default value" operator of the designer).</summary>
    public sealed class FirstNonNullValue : ValueExpression
    {
        /// <summary>Creates the choice of the first non-null value among <paramref name="candidates"/>.</summary>
        public FirstNonNullValue(IEnumerable<ValueExpression> candidates)
        {
            Candidates = candidates.ToList();
        }

        /// <summary>Values tried in order.</summary>
        public IReadOnlyList<ValueExpression> Candidates { get; }

        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Candidates.SelectMany(p => p.Fields);

        /// <inheritdoc />
        public override string ToString() => string.Join(" ?? ", Candidates);
    }

    /// <summary>Date and time when the workflow runs ("Process > Execution Time").</summary>
    public sealed class CurrentTimeValue : ValueExpression
    {
        /// <inheritdoc />
        public override string ToString() => "now";
    }

    /// <summary>An operation of the designer (Increment by, Add days, Multiply by…).</summary>
    public sealed class OperationValue : ValueExpression
    {
        /// <summary>Creates the operation <paramref name="operator"/> applied to <paramref name="operands"/>.</summary>
        public OperationValue(string @operator, IEnumerable<ValueExpression> operands)
        {
            Operator = @operator;
            Operands = operands.ToList();
        }

        /// <summary>The <c>ExpressionOperator</c> as written in the XAML (Add, Subtract, Multiply, AddDays…).</summary>
        public string Operator { get; }

        /// <summary>Operands in order; for a date operation, the date then the <see cref="DurationValue"/> or number.</summary>
        public IReadOnlyList<ValueExpression> Operands { get; }

        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Operands.SelectMany(p => p.Fields);

        /// <inheritdoc />
        public override string ToString() => Operator + "(" + string.Join(", ", Operands) + ")";
    }

    /// <summary>An output of an earlier step: a custom workflow activity or a "Perform action" step.</summary>
    public sealed class StepOutputValue : ValueExpression
    {
        /// <summary>Creates a reference to the output <paramref name="output"/> of the step <paramref name="stepId"/>; <paramref name="fromAction"/> is true for a Perform action step.</summary>
        public StepOutputValue(string stepId, string output, bool fromAction = false)
        {
            StepId = stepId;
            Output = output;
            FromAction = fromAction;
        }

        /// <summary>True for an output of a "Perform action" step (available in the flow), false for a custom workflow activity.</summary>
        public bool FromAction { get; }

        /// <summary>Designer name of the step that produces the output.</summary>
        public string StepId { get; }
        /// <summary>Name of the output argument or response parameter.</summary>
        public string Output { get; }

        /// <inheritdoc />
        public override string ToString() => StepId + "." + Output;
    }

    /// <summary>An expression the parser does not understand; kept verbatim for the gap report.</summary>
    public sealed class UnknownValue : ValueExpression
    {
        /// <summary>Creates an unreadable value from its source text.</summary>
        public UnknownValue(string expression)
        {
            Expression = expression;
        }

        /// <summary>The expression as written in the XAML.</summary>
        public string Expression { get; }

        /// <inheritdoc />
        public override string ToString() => Expression;
    }
}

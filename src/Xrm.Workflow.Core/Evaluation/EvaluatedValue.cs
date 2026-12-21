using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Evaluation
{
    /// <summary>Kind of an <see cref="EvaluatedValue"/>, close to the Dataverse attribute types.</summary>
    public enum ValueKind
    {
        /// <summary>No value.</summary>
        Null,
        /// <summary>Text (<see cref="string"/>).</summary>
        String,
        /// <summary>Whole number (<see cref="int"/>).</summary>
        Integer,
        /// <summary>Decimal number (<see cref="decimal"/>).</summary>
        Decimal,
        /// <summary>Floating point number (<see cref="double"/>).</summary>
        Double,
        /// <summary>Currency amount (<see cref="decimal"/>).</summary>
        Money,
        /// <summary>Two options (<see cref="bool"/>).</summary>
        Boolean,
        /// <summary>Choice: the option value (<see cref="int"/>).</summary>
        OptionSet,
        /// <summary>Lookup to a record (<see cref="RecordId"/>).</summary>
        EntityReference,
        /// <summary>Date and time in UTC (<see cref="System.DateTime"/>).</summary>
        DateTime,
        /// <summary>Duration typed in the designer (<see cref="DurationValue"/>), used as an operand of a date operation.</summary>
        Duration,
        /// <summary>Recipients of an e-mail (list of <see cref="RecordId"/>).</summary>
        PartyList,
    }

    /// <summary>A record: table, id and, when known, its name (primary column).</summary>
    public readonly struct RecordId : IEquatable<RecordId>
    {
        /// <summary>Creates a record identifier.</summary>
        /// <param name="entity">Logical name of the table.</param>
        /// <param name="id">Id of the record.</param>
        /// <param name="name">Name of the record (value of its primary column), when known.</param>
        public RecordId(string entity, Guid id, string? name = null)
        {
            Entity = entity ?? throw new ArgumentNullException(nameof(entity));
            Id = id;
            Name = name;
        }

        /// <summary>Logical name of the table.</summary>
        public string Entity { get; }

        /// <summary>Id of the record.</summary>
        public Guid Id { get; }

        /// <summary>Name of the record (value of its primary column), when known.</summary>
        public string? Name { get; }

        /// <summary>True when both designate the same record: same table (ignoring case) and same id. The name is not compared.</summary>
        public bool Equals(RecordId other) => Id == other.Id && string.Equals(Entity, other.Entity, StringComparison.OrdinalIgnoreCase);

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is RecordId other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => Id.GetHashCode();

        /// <inheritdoc />
        public override string ToString() => (Entity ?? string.Empty) + "(" + Id.ToString("D") + ")" + (Name == null ? string.Empty : " " + Name);
    }

    /// <summary>A typed value computed by <see cref="ValueEvaluator"/> or returned by an <see cref="IRecordValueSource"/>.</summary>
    public sealed class EvaluatedValue
    {
        private readonly string? _label;

        private EvaluatedValue(ValueKind kind, object? value, string? label = null)
        {
            Kind = kind;
            Value = value;
            _label = label;
        }

        /// <summary>No value: empty column, empty lookup, or a cleared value.</summary>
        public static EvaluatedValue Null { get; } = new EvaluatedValue(ValueKind.Null, null);

        /// <summary>Kind of the value, which tells the CLR type of <see cref="Value"/>.</summary>
        public ValueKind Kind { get; }

        /// <summary>
        /// CLR value by kind: string, int, decimal, double, decimal (Money), bool, int (OptionSet value),
        /// <see cref="RecordId"/>, DateTime (UTC), <see cref="DurationValue"/>, IReadOnlyList&lt;RecordId&gt; (PartyList); null for Null.
        /// </summary>
        public object? Value { get; }

        /// <summary>True for <see cref="ValueKind.Null"/>.</summary>
        public bool IsNull => Kind == ValueKind.Null;

        /// <summary>
        /// Text used when the value is joined into a text: the label of a choice, the name of a looked-up record
        /// (as the workflow engine does), otherwise the value formatted with the invariant culture. Null for
        /// <see cref="ValueKind.Null"/>. In a <see cref="TextTemplate"/>, the evaluator formats numbers and dates with
        /// <see cref="EvaluationOptions.FormatProvider"/> instead.
        /// </summary>
        public string? DisplayText => Text(CultureInfo.InvariantCulture);

        /// <summary>A text.</summary>
        public static EvaluatedValue FromString(string value) => new EvaluatedValue(ValueKind.String, value ?? throw new ArgumentNullException(nameof(value)));

        /// <summary>A whole number.</summary>
        public static EvaluatedValue FromInteger(int value) => new EvaluatedValue(ValueKind.Integer, value);

        /// <summary>A decimal number.</summary>
        public static EvaluatedValue FromDecimal(decimal value) => new EvaluatedValue(ValueKind.Decimal, value);

        /// <summary>A floating point number.</summary>
        public static EvaluatedValue FromDouble(double value) => new EvaluatedValue(ValueKind.Double, value);

        /// <summary>A currency amount.</summary>
        public static EvaluatedValue FromMoney(decimal value) => new EvaluatedValue(ValueKind.Money, value);

        /// <summary>A two options value.</summary>
        public static EvaluatedValue FromBoolean(bool value) => new EvaluatedValue(ValueKind.Boolean, value);

        /// <summary>A choice: its value and, when known, its label (used when the choice is joined into a text).</summary>
        public static EvaluatedValue FromOptionSet(int value, string? label = null) => new EvaluatedValue(ValueKind.OptionSet, value, label);

        /// <summary>A lookup: the table, the id and, when known, the record name (used when the lookup is joined into a text).</summary>
        public static EvaluatedValue FromEntityReference(string entity, Guid id, string? name = null) =>
            new EvaluatedValue(ValueKind.EntityReference, new RecordId(entity, id, name), name);

        /// <summary>A date and time; a local time is converted to UTC, an unspecified one is taken as UTC.</summary>
        public static EvaluatedValue FromDateTime(DateTime value) => new EvaluatedValue(ValueKind.DateTime, ToUtc(value));

        /// <summary>A duration typed in the designer.</summary>
        public static EvaluatedValue FromDuration(DurationValue value) => new EvaluatedValue(ValueKind.Duration, value ?? throw new ArgumentNullException(nameof(value)));

        /// <summary>Recipients of an e-mail.</summary>
        public static EvaluatedValue FromPartyList(IEnumerable<RecordId> parties) =>
            new EvaluatedValue(ValueKind.PartyList, (parties ?? throw new ArgumentNullException(nameof(parties))).ToList().AsReadOnly());

        /// <summary>
        /// Conversion to the kind of the activity argument: Integer to Decimal / Double / Money, Decimal to Money / Double,
        /// Money to Decimal, OptionSet to Integer and back, any kind to String (DisplayText), Null to any kind.
        /// A value converted to its own kind is returned as it is. False when the conversion is not one of these.
        /// </summary>
        public bool TryConvert(ValueKind target, out EvaluatedValue? converted)
        {
            converted = Convert(target);
            return converted != null;
        }

        private EvaluatedValue? Convert(ValueKind target)
        {
            if (Kind == target || Kind == ValueKind.Null) return this;
            if (target == ValueKind.String) return FromString(DisplayText ?? string.Empty);

            switch (Kind)
            {
                case ValueKind.Integer:
                    var integer = (int)Value!;
                    switch (target)
                    {
                        case ValueKind.Decimal: return FromDecimal(integer);
                        case ValueKind.Double: return FromDouble(integer);
                        case ValueKind.Money: return FromMoney(integer);
                        case ValueKind.OptionSet: return FromOptionSet(integer);
                    }
                    break;
                case ValueKind.Decimal:
                    if (target == ValueKind.Money) return FromMoney((decimal)Value!);
                    if (target == ValueKind.Double) return FromDouble((double)(decimal)Value!);
                    break;
                case ValueKind.Money:
                    if (target == ValueKind.Decimal) return FromDecimal((decimal)Value!);
                    break;
                case ValueKind.OptionSet:
                    if (target == ValueKind.Integer) return FromInteger((int)Value!);
                    break;
            }
            return null;
        }

        /// <summary>Text of the value when joined into a text, numbers and dates formatted with <paramref name="provider"/>.</summary>
        internal string? Text(IFormatProvider provider)
        {
            if (_label != null) return _label;
            switch (Value)
            {
                case null: return null;
                case string text: return text;
                case int number: return number.ToString(provider);
                case decimal number: return number.ToString(provider);
                case double number: return number.ToString("R", provider);
                case bool boolean: return boolean ? "True" : "False";
                case DateTime date: return date.ToString(provider);
                case RecordId record: return record.Id.ToString("D");
                case IReadOnlyList<RecordId> parties: return string.Join("; ", parties.Select(p => p.Name ?? p.Id.ToString("D")));
                default: return Value.ToString();
            }
        }

        /// <inheritdoc />
        public override string ToString() => Kind + (IsNull ? string.Empty : " " + DisplayText);

        private static DateTime ToUtc(DateTime value) =>
            value.Kind == DateTimeKind.Utc ? value
            : value.Kind == DateTimeKind.Local ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}

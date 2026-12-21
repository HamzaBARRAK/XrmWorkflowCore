using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Evaluation
{
    /// <summary>
    /// Computes a value of a workflow (<see cref="ValueExpression"/>) for the record it runs on, for example to prefill the
    /// inputs of a custom workflow activity run alone. Record values come from an <see cref="IRecordValueSource"/> given by
    /// the caller: the evaluator never calls Dataverse and never writes anything.
    /// </summary>
    /// <remarks>
    /// Whatever cannot be computed locally is reported as <see cref="EvaluationStatus.InputRequired"/> with a reason and a
    /// message, never guessed: outputs of earlier steps, records created by earlier steps, operations with a null operand,
    /// and operators whose shape is not confirmed in the classic designer. Never throws for an expression produced by the
    /// parser. Literals are read with the invariant culture.
    /// </remarks>
    public static class ValueEvaluator
    {
        private static readonly Regex DateParts = new Regex(@"^\s*\d+(\s*,\s*\d+){2,6}\s*$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Evaluates a value of the workflow for the record it runs on.
        /// A null expression (argument left empty in the designer) returns <see cref="EvaluationStatus.NotSet"/>.
        /// </summary>
        /// <param name="expression">The value, as read by <see cref="Parsing.WorkflowXamlParser"/>.</param>
        /// <param name="source">Column values of the primary record and of the records reached through its lookups.</param>
        /// <param name="options">Execution time and formatting; null for the defaults.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
        public static EvaluationResult Evaluate(ValueExpression? expression, IRecordValueSource source, EvaluationOptions? options = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (expression == null) return EvaluationResult.NotSet("The argument has no value in the workflow.");
            return new Session(source, options).Evaluate(expression);
        }

        /// <summary>
        /// Evaluates the input <paramref name="input"/> of a custom workflow activity step. An input left empty in the designer,
        /// which the parser reads as a null literal, and an input absent from the step return <see cref="EvaluationStatus.NotSet"/>:
        /// the caller then applies the activity's default value or asks the user.
        /// </summary>
        /// <param name="step">The custom workflow activity step.</param>
        /// <param name="input">Name of the input argument (<c>x:Key</c> in the XAML), compared ignoring case.</param>
        /// <param name="source">Column values of the primary record and of the records reached through its lookups.</param>
        /// <param name="options">Execution time and formatting; null for the defaults.</param>
        /// <exception cref="ArgumentNullException"><paramref name="step"/>, <paramref name="input"/> or <paramref name="source"/> is null.</exception>
        public static EvaluationResult EvaluateInput(CustomActivityStep step, string input, IRecordValueSource source, EvaluationOptions? options = null)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (source == null) throw new ArgumentNullException(nameof(source));

            var expression = step.Inputs.Where(i => string.Equals(i.Key, input, StringComparison.OrdinalIgnoreCase)).Select(i => i.Value).FirstOrDefault();
            if (expression == null) return EvaluationResult.NotSet("The step " + step.Id + " has no input " + input + ".");
            if (expression is LiteralValue literal && literal.Type == LiteralType.Null)
                return EvaluationResult.NotSet("The input " + input + " of " + step.Id + " is left empty in the workflow.");
            return Evaluate(expression, source, options);
        }

        private sealed class Session
        {
            private readonly IRecordValueSource _source;
            private readonly DateTime _now;
            private readonly IFormatProvider _format;

            public Session(IRecordValueSource source, EvaluationOptions? options)
            {
                _source = source;
                _now = (DateTime)EvaluatedValue.FromDateTime(options?.Now ?? DateTime.UtcNow).Value!;
                _format = options?.FormatProvider ?? CultureInfo.InvariantCulture;
            }

            public EvaluationResult Evaluate(ValueExpression expression)
            {
                switch (expression)
                {
                    case LiteralValue literal:
                        return Literal(literal);
                    case FieldValue field:
                        return Field(field);
                    case TextTemplate text:
                        return Text(text);
                    case FirstNonNullValue first:
                        return FirstNonNull(first);
                    case CurrentTimeValue _:
                        return EvaluationResult.Complete(EvaluatedValue.FromDateTime(_now));
                    case DurationValue duration:
                        return EvaluationResult.Complete(EvaluatedValue.FromDuration(duration));
                    case PartyListValue parties:
                        return PartyList(parties);
                    case OperationValue operation:
                        return Operation(operation);
                    case StepOutputValue output:
                        return EvaluationResult.InputRequired(EvaluationReason.StepOutput,
                            "The value is the output " + output.Output + " of the step " + output.StepId + ", which is not run: type the value.");
                    case UnknownValue unknown:
                        return EvaluationResult.InputRequired(EvaluationReason.UnknownExpression,
                            "The expression \"" + unknown.Expression + "\" could not be read from the workflow: type the value.");
                    default:
                        return EvaluationResult.InputRequired(EvaluationReason.UnknownExpression,
                            "The value " + expression + " (" + expression.GetType().Name + ") cannot be evaluated: type the value.");
                }
            }

            private static EvaluationResult Literal(LiteralValue literal)
            {
                var text = literal.Text;
                var invariant = CultureInfo.InvariantCulture;
                switch (literal.Type)
                {
                    case LiteralType.Null:
                        return EvaluationResult.Complete(EvaluatedValue.Null);
                    case LiteralType.String:
                        return EvaluationResult.Complete(EvaluatedValue.FromString(text ?? string.Empty));
                    case LiteralType.Integer:
                        if (int.TryParse(text, NumberStyles.Integer, invariant, out var integer)) return EvaluationResult.Complete(EvaluatedValue.FromInteger(integer));
                        break;
                    case LiteralType.Decimal:
                        if (decimal.TryParse(text, NumberStyles.Float, invariant, out var number)) return EvaluationResult.Complete(EvaluatedValue.FromDecimal(number));
                        break;
                    case LiteralType.Money:
                        if (decimal.TryParse(text, NumberStyles.Float, invariant, out var money)) return EvaluationResult.Complete(EvaluatedValue.FromMoney(money));
                        break;
                    case LiteralType.Double:
                        if (double.TryParse(text, NumberStyles.Float, invariant, out var real)) return EvaluationResult.Complete(EvaluatedValue.FromDouble(real));
                        break;
                    case LiteralType.Boolean:
                        if (bool.TryParse(text, out var boolean)) return EvaluationResult.Complete(EvaluatedValue.FromBoolean(boolean));
                        break;
                    case LiteralType.OptionSet:
                        if (int.TryParse(text, NumberStyles.Integer, invariant, out var option)) return EvaluationResult.Complete(EvaluatedValue.FromOptionSet(option));
                        break;
                    case LiteralType.EntityReference:
                        if (!string.IsNullOrEmpty(literal.Entity) && Guid.TryParse(text, out var id))
                            return EvaluationResult.Complete(EvaluatedValue.FromEntityReference(literal.Entity!, id));
                        break;
                    case LiteralType.DateTime:
                        if (TryParseDate(text, out var date)) return EvaluationResult.Complete(EvaluatedValue.FromDateTime(date));
                        break;
                }
                return EvaluationResult.InputRequired(EvaluationReason.UnsupportedLiteral,
                    "The constant \"" + text + "\" (" + literal.Type + ") cannot be read: type the value.");
            }

            /// <summary>A date literal: <c>New DateTime(year, month, day[, hour, minute, second])</c> parts, or a date text in invariant culture.</summary>
            private static bool TryParseDate(string? text, out DateTime date)
            {
                date = default;
                if (string.IsNullOrWhiteSpace(text)) return false;
                if (DateParts.IsMatch(text!))
                {
                    var parts = text!.Split(',').Select(p => int.Parse(p.Trim(), NumberStyles.None, CultureInfo.InvariantCulture)).ToList();
                    while (parts.Count < 6) parts.Add(0);
                    try
                    {
                        date = new DateTime(parts[0], parts[1], parts[2], parts[3], parts[4], parts[5], DateTimeKind.Utc);
                        return true;
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        return false;
                    }
                }
                return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out date);
            }

            private EvaluationResult Field(FieldValue field)
            {
                switch (field.Record.Kind)
                {
                    case RecordKind.Primary:
                    case RecordKind.Related:
                        var value = _source.GetValue(field.Record, field.Attribute);
                        return value == null
                            ? EvaluationResult.InputRequired(EvaluationReason.ValueUnavailable,
                                "The column " + field.Attribute + " of " + Describe(field.Record) + " could not be read: type the value.")
                            : EvaluationResult.Complete(value);
                    case RecordKind.CreatedByStep:
                        return EvaluationResult.InputRequired(EvaluationReason.RecordCreatedByStep,
                            "The value is the column " + field.Attribute + " of the record created by the step " + field.Record.StepId
                            + ", which does not exist when the activity is run alone: type the value.");
                    default:
                        return EvaluationResult.InputRequired(EvaluationReason.UnknownRecord,
                            "The value is the column " + field.Attribute + " of a record that could not be identified (" + field.Record.Raw + "): type the value.");
                }
            }

            private static string Describe(RecordReference record) =>
                record.Kind == RecordKind.Primary
                    ? "the primary record" + (record.Entity == null ? string.Empty : " (" + record.Entity + ")")
                    : "the record of the lookup " + record.LookupAttribute + (record.Entity == null ? string.Empty : " (" + record.Entity + ")");

            private EvaluationResult Text(TextTemplate template)
            {
                var text = new StringBuilder();
                foreach (var part in template.Parts)
                {
                    var result = Evaluate(part);
                    if (!result.IsComplete) return result;
                    text.Append(result.Value!.Text(_format));
                }
                return EvaluationResult.Complete(EvaluatedValue.FromString(text.ToString()));
            }

            private EvaluationResult FirstNonNull(FirstNonNullValue first)
            {
                foreach (var candidate in first.Candidates)
                {
                    var result = Evaluate(candidate);
                    if (!result.IsComplete || !result.Value!.IsNull) return result;
                }
                return EvaluationResult.Complete(EvaluatedValue.Null);
            }

            private EvaluationResult PartyList(PartyListValue list)
            {
                var parties = new List<RecordId>();
                foreach (var party in list.Parties)
                {
                    var result = Evaluate(party);
                    if (!result.IsComplete) return result;
                    switch (result.Value!.Value)
                    {
                        case RecordId record:
                            parties.Add(record);
                            break;
                        case IReadOnlyList<RecordId> records:
                            parties.AddRange(records);
                            break;
                        default:
                            return EvaluationResult.InputRequired(EvaluationReason.InvalidOperands,
                                "The recipient " + party + " is not a record (" + result.Value.Kind + "): type the recipients.");
                    }
                }
                return EvaluationResult.Complete(EvaluatedValue.FromPartyList(parties));
            }

            private EvaluationResult Operation(OperationValue operation)
            {
                var name = operation.Operator;
                if (name != "Add" && name != "Subtract" && name != "Multiply" && name != "Divide")
                    return EvaluationResult.InputRequired(EvaluationReason.UnsupportedOperator,
                        "The operator " + name + " is not supported (not confirmed in the classic designer): type the value.");

                var operands = new List<EvaluatedValue>();
                foreach (var operand in operation.Operands)
                {
                    var result = Evaluate(operand);
                    if (!result.IsComplete) return result;
                    operands.Add(result.Value!);
                }

                if (operands.Count != 2)
                    return EvaluationResult.InputRequired(EvaluationReason.InvalidOperands,
                        "The operator " + name + " needs 2 operands, the workflow gives " + operands.Count + ": type the value.");
                if (operands.Any(o => o.IsNull))
                    return EvaluationResult.InputRequired(EvaluationReason.NullOperand,
                        "An operand of " + operation + " is empty; the result of the workflow engine is not reproduced: type the value.");

                var left = operands[0];
                var right = operands[1];
                if (left.Kind == ValueKind.DateTime || right.Kind == ValueKind.DateTime || left.Kind == ValueKind.Duration || right.Kind == ValueKind.Duration)
                    return DateOperation(name, left, right, operation);
                if (IsNumber(left.Kind) && IsNumber(right.Kind))
                    return Arithmetic(name, left, right, operation);
                return EvaluationResult.InputRequired(EvaluationReason.InvalidOperands,
                    "The operator " + name + " cannot be applied to " + left.Kind + " and " + right.Kind + ": type the value.");
            }

            /// <summary>
            /// The only date operation confirmed in the classic designer: <c>Add</c> of a date and an <c>XrmTimeSpan</c> duration
            /// ("N days after", wait timeouts). Any other date operation is reported, not guessed.
            /// </summary>
            private static EvaluationResult DateOperation(string name, EvaluatedValue left, EvaluatedValue right, OperationValue operation)
            {
                if (name != "Add" || left.Kind != ValueKind.DateTime || right.Kind != ValueKind.Duration)
                    return EvaluationResult.InputRequired(EvaluationReason.UnsupportedOperator,
                        "The operation " + name + " on " + left.Kind + " and " + right.Kind + " is not supported: type the value.");

                var duration = (DurationValue)right.Value!;
                try
                {
                    var date = ((DateTime)left.Value!).AddYears(duration.Years).AddMonths(duration.Months).AddDays(duration.Days)
                        .AddHours(duration.Hours).AddMinutes(duration.Minutes);
                    return EvaluationResult.Complete(EvaluatedValue.FromDateTime(date));
                }
                catch (ArgumentOutOfRangeException)
                {
                    return EvaluationResult.InputRequired(EvaluationReason.InvalidOperands, "The result of " + operation + " is out of the date range: type the value.");
                }
            }

            private static bool IsNumber(ValueKind kind) =>
                kind == ValueKind.Integer || kind == ValueKind.Decimal || kind == ValueKind.Double || kind == ValueKind.Money;

            /// <summary>
            /// Arithmetic on two numbers. The result has the kind of the first operand. With an Integer first operand, a
            /// division gives a Decimal, and so does a result that is not a whole number (decimal second operand).
            /// </summary>
            private static EvaluationResult Arithmetic(string name, EvaluatedValue left, EvaluatedValue right, OperationValue operation)
            {
                try
                {
                    if (left.Kind == ValueKind.Double || right.Kind == ValueKind.Double)
                    {
                        var a = ToDouble(left);
                        var b = ToDouble(right);
                        if (name == "Divide" && b == 0) return DivisionByZero(operation);
                        var real = name == "Add" ? a + b : name == "Subtract" ? a - b : name == "Multiply" ? a * b : a / b;
                        if (double.IsInfinity(real) || double.IsNaN(real)) return OutOfRange(operation);
                        return EvaluationResult.Complete(left.Kind == ValueKind.Double ? EvaluatedValue.FromDouble(real) : FromDecimal(left.Kind, (decimal)real));
                    }

                    var x = ToDecimal(left);
                    var y = ToDecimal(right);
                    if (name == "Divide" && y == 0) return DivisionByZero(operation);
                    var result = name == "Add" ? x + y : name == "Subtract" ? x - y : name == "Multiply" ? x * y : x / y;
                    var kind = name == "Divide" && left.Kind == ValueKind.Integer ? ValueKind.Decimal : left.Kind;
                    return EvaluationResult.Complete(FromDecimal(kind, result));
                }
                catch (OverflowException)
                {
                    return OutOfRange(operation);
                }
            }

            private static EvaluatedValue FromDecimal(ValueKind kind, decimal value)
            {
                switch (kind)
                {
                    case ValueKind.Integer:
                        return value == decimal.Truncate(value) && value >= int.MinValue && value <= int.MaxValue
                            ? EvaluatedValue.FromInteger((int)value)
                            : EvaluatedValue.FromDecimal(value);
                    case ValueKind.Money:
                        return EvaluatedValue.FromMoney(value);
                    case ValueKind.Double:
                        return EvaluatedValue.FromDouble((double)value);
                    default:
                        return EvaluatedValue.FromDecimal(value);
                }
            }

            private static double ToDouble(EvaluatedValue value) => value.Value is double d ? d : value.Value is int i ? i : (double)(decimal)value.Value!;

            private static decimal ToDecimal(EvaluatedValue value) => value.Value is int i ? i : (decimal)value.Value!;

            private static EvaluationResult DivisionByZero(OperationValue operation) =>
                EvaluationResult.InputRequired(EvaluationReason.DivisionByZero, "Division by zero in " + operation + ": type the value.");

            private static EvaluationResult OutOfRange(OperationValue operation) =>
                EvaluationResult.InputRequired(EvaluationReason.InvalidOperands, "The result of " + operation + " is out of range: type the value.");
        }
    }
}

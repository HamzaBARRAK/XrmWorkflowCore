using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>The test of a condition branch or of a wait condition.</summary>
    public abstract class ConditionExpression
    {
        /// <summary>Dynamic values used by this condition, including nested ones.</summary>
        public abstract IEnumerable<FieldValue> Fields { get; }

        /// <summary>True when the condition, or one of its parts, could not be read.</summary>
        public virtual bool HasUnknownParts => false;
    }

    /// <summary>A column compared with values (<c>EvaluateCondition</c>).</summary>
    public sealed class ComparisonCondition : ConditionExpression
    {
        /// <summary>Creates a comparison of <paramref name="operand"/> with <paramref name="values"/> using <paramref name="operator"/>.</summary>
        public ComparisonCondition(ValueExpression operand, string @operator, IEnumerable<ValueExpression> values)
        {
            Operand = operand;
            Operator = @operator;
            Values = values.ToList();
        }

        /// <summary>The value tested, usually a column of a record.</summary>
        public ValueExpression Operand { get; }

        /// <summary>The <c>ConditionOperator</c> as written in the XAML (Equal, GreaterThan, Null, BeginsWith, OlderThanXDays…).</summary>
        public string Operator { get; }

        /// <summary>Values the operand is compared with; empty for operators such as Null or NotNull.</summary>
        public IReadOnlyList<ValueExpression> Values { get; }

        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Operand.Fields.Concat(Values.SelectMany(v => v.Fields));

        /// <summary>True when the operand or one of the values is an <see cref="UnknownValue"/>.</summary>
        public override bool HasUnknownParts => Operand is UnknownValue || Values.Any(v => v is UnknownValue);

        /// <inheritdoc />
        public override string ToString() => Operand + " " + Operator + (Values.Count == 0 ? string.Empty : " " + string.Join(", ", Values));
    }

    /// <summary>Two conditions combined with And or Or (<c>EvaluateLogicalCondition</c>).</summary>
    public sealed class LogicalCondition : ConditionExpression
    {
        /// <summary>Creates the combination of two conditions with Or (<paramref name="isOr"/> true) or And.</summary>
        public LogicalCondition(bool isOr, ConditionExpression left, ConditionExpression right)
        {
            IsOr = isOr;
            Left = left;
            Right = right;
        }

        /// <summary>True for Or, false for And.</summary>
        public bool IsOr { get; }
        /// <summary>First operand of the combination.</summary>
        public ConditionExpression Left { get; }
        /// <summary>Second operand of the combination.</summary>
        public ConditionExpression Right { get; }

        /// <inheritdoc />
        public override IEnumerable<FieldValue> Fields => Left.Fields.Concat(Right.Fields);

        /// <inheritdoc />
        public override bool HasUnknownParts => Left.HasUnknownParts || Right.HasUnknownParts;

        /// <inheritdoc />
        public override string ToString() => "(" + Left + (IsOr ? " or " : " and ") + Right + ")";
    }

    /// <summary>A condition the parser does not understand; kept verbatim for the gap report.</summary>
    public sealed class UnknownCondition : ConditionExpression
    {
        /// <summary>Creates an unreadable condition from its source text.</summary>
        public UnknownCondition(string expression)
        {
            Expression = expression;
        }

        /// <summary>The condition as written in the XAML.</summary>
        public string Expression { get; }

        /// <summary>Always empty: the dynamic values of an unreadable condition are not known.</summary>
        public override IEnumerable<FieldValue> Fields => Enumerable.Empty<FieldValue>();

        /// <summary>Always true.</summary>
        public override bool HasUnknownParts => true;

        /// <inheritdoc />
        public override string ToString() => "? " + Expression;
    }
}

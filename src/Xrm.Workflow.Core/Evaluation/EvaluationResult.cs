using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Evaluation
{
    /// <summary>Outcome of an evaluation.</summary>
    public enum EvaluationStatus
    {
        /// <summary>The value was computed.</summary>
        Complete,

        /// <summary>The value cannot be computed locally: the user must type it. See <see cref="EvaluationResult.Reason"/>.</summary>
        InputRequired,

        /// <summary>The argument has no value in the workflow (left empty in the designer).</summary>
        NotSet,
    }

    /// <summary>Why a value cannot be computed (<see cref="EvaluationStatus.InputRequired"/>).</summary>
    public enum EvaluationReason
    {
        /// <summary>No problem: the value was computed, or the argument is not set.</summary>
        None,

        /// <summary>Value of a record created by an earlier step: the record does not exist when the activity is run alone.</summary>
        RecordCreatedByStep,

        /// <summary>Output of an earlier custom workflow activity or "Perform action" step, which is not run.</summary>
        StepOutput,

        /// <summary>Column of a record the parser could not identify (<see cref="RecordKind.Unknown"/>).</summary>
        UnknownRecord,

        /// <summary>Expression the parser did not understand (<see cref="UnknownValue"/>).</summary>
        UnknownExpression,

        /// <summary><see cref="LiteralType.Other"/>, or a literal whose text cannot be read.</summary>
        UnsupportedLiteral,

        /// <summary>Operation whose operator, or whose operands for that operator, are not confirmed in the classic designer.</summary>
        UnsupportedOperator,

        /// <summary>Operand count or kinds not valid for the operator, or a result out of range.</summary>
        InvalidOperands,

        /// <summary>An operand of an operation is null: the behaviour of the workflow engine is not reproduced.</summary>
        NullOperand,

        /// <summary>Division by zero.</summary>
        DivisionByZero,

        /// <summary>The <see cref="IRecordValueSource"/> could not read the column (it returned null).</summary>
        ValueUnavailable,
    }

    /// <summary>A computed value, or the reason it cannot be computed.</summary>
    public sealed class EvaluationResult
    {
        private EvaluationResult(EvaluationStatus status, EvaluatedValue? value, EvaluationReason reason, string? message)
        {
            Status = status;
            Value = value;
            Reason = reason;
            Message = message;
        }

        /// <summary>Whether the value was computed, must be typed by the user, or is not set in the workflow.</summary>
        public EvaluationStatus Status { get; }

        /// <summary>True when <see cref="Status"/> is <see cref="EvaluationStatus.Complete"/>.</summary>
        public bool IsComplete => Status == EvaluationStatus.Complete;

        /// <summary>Computed value; null unless complete.</summary>
        public EvaluatedValue? Value { get; }

        /// <summary>Why the value cannot be computed; <see cref="EvaluationReason.None"/> unless input is required.</summary>
        public EvaluationReason Reason { get; }

        /// <summary>Readable explanation in English, naming the step, output, column or operator involved. Null when complete.</summary>
        public string? Message { get; }

        /// <inheritdoc />
        public override string ToString() => IsComplete ? "Complete: " + Value : Status + (Reason == EvaluationReason.None ? string.Empty : " (" + Reason + ")") + (Message == null ? string.Empty : ": " + Message);

        internal static EvaluationResult Complete(EvaluatedValue value) => new EvaluationResult(EvaluationStatus.Complete, value, EvaluationReason.None, null);

        internal static EvaluationResult NotSet(string message) => new EvaluationResult(EvaluationStatus.NotSet, null, EvaluationReason.None, message);

        internal static EvaluationResult InputRequired(EvaluationReason reason, string message) => new EvaluationResult(EvaluationStatus.InputRequired, null, reason, message);
    }
}

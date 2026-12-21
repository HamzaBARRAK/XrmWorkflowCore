using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Evaluation
{
    /// <summary>
    /// Column values of the record the workflow runs on, provided by the caller: the library itself never calls Dataverse.
    /// </summary>
    public interface IRecordValueSource
    {
        /// <summary>
        /// Value of a column of the primary record (<see cref="RecordKind.Primary"/>) or of a record reached through a lookup
        /// of the primary record (<see cref="RecordKind.Related"/>). Never called for other record kinds.
        /// Returns <see cref="EvaluatedValue.Null"/> when the column is empty or the lookup is empty,
        /// and null when the value cannot be read (unknown column, no access, record not found).
        /// </summary>
        /// <param name="record">The primary record or a related record.</param>
        /// <param name="attribute">Logical name of the column.</param>
        EvaluatedValue? GetValue(RecordReference record, string attribute);
    }
}

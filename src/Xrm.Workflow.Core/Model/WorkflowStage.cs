namespace Xrm.Workflow.Core.Model
{
    /// <summary>Values of the <c>createstage</c>, <c>updatestage</c> and <c>deletestage</c> columns (real-time workflows).</summary>
    public enum WorkflowStage
    {
        /// <summary>Before the core operation, in the same transaction.</summary>
        PreOperation = 20,
        /// <summary>After the core operation, in the same transaction.</summary>
        PostOperation = 40,
    }
}

namespace Xrm.Workflow.Core.Model
{
    /// <summary>Values of the <c>runas</c> column of the Dataverse <c>workflow</c> table.</summary>
    public enum WorkflowRunAs
    {
        /// <summary>Runs with the privileges of the workflow owner.</summary>
        Owner = 0,
        /// <summary>Runs with the privileges of the user who made the change (real-time workflows only).</summary>
        CallingUser = 1,
    }
}

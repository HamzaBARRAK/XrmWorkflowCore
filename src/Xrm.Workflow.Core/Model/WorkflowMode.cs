namespace Xrm.Workflow.Core.Model
{
    /// <summary>Values of the <c>mode</c> column of the Dataverse <c>workflow</c> table.</summary>
    public enum WorkflowMode
    {
        /// <summary>Background (asynchronous) workflow, run by the asynchronous service.</summary>
        Background = 0,
        /// <summary>Real-time (synchronous) workflow, run in the operation that triggers it.</summary>
        RealTime = 1,
    }
}

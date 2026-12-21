namespace Xrm.Workflow.Core.Model
{
    /// <summary>Values of the <c>category</c> column of the Dataverse <c>workflow</c> table.</summary>
    public enum WorkflowCategory
    {
        /// <summary>Classic workflow: the only category audited and converted in V1.</summary>
        Workflow = 0,
        /// <summary>Dialog (deprecated interactive process).</summary>
        Dialog = 1,
        /// <summary>Business rule.</summary>
        BusinessRule = 2,
        /// <summary>Action (custom process action).</summary>
        Action = 3,
        /// <summary>Business process flow.</summary>
        BusinessProcessFlow = 4,
        /// <summary>Modern flow (cloud flow stored in Dataverse).</summary>
        ModernFlow = 5,
    }
}

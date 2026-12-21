namespace Xrm.Workflow.Core.Model
{
    /// <summary>Values of the <c>scope</c> column of the Dataverse <c>workflow</c> table (same codes as the flow trigger scope).</summary>
    public enum WorkflowScope
    {
        /// <summary>Records owned by the workflow owner.</summary>
        User = 1,
        /// <summary>Records of the business unit of the workflow owner.</summary>
        BusinessUnit = 2,
        /// <summary>Records of the business unit of the workflow owner and of its child business units.</summary>
        ParentChildBusinessUnits = 3,
        /// <summary>Every record of the organization.</summary>
        Organization = 4,
    }
}

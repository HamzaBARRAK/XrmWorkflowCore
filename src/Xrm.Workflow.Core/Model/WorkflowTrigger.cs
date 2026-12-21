using System;
using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>When a workflow starts, read from the trigger columns of the <c>workflow</c> table.</summary>
    public sealed class WorkflowTrigger
    {
        /// <summary>Creates a trigger from already interpreted values; see <see cref="FromColumns"/> to read the table columns.</summary>
        public WorkflowTrigger(
            bool onCreate,
            bool onDelete,
            bool onUpdate,
            IEnumerable<string>? updateAttributes = null,
            bool onDemand = false,
            bool asChildWorkflow = false,
            WorkflowStage createStage = WorkflowStage.PostOperation,
            WorkflowStage updateStage = WorkflowStage.PostOperation,
            WorkflowStage deleteStage = WorkflowStage.PreOperation)
        {
            OnCreate = onCreate;
            OnDelete = onDelete;
            OnUpdate = onUpdate;
            UpdateAttributes = (updateAttributes ?? Enumerable.Empty<string>()).ToList();
            OnDemand = onDemand;
            AsChildWorkflow = asChildWorkflow;
            CreateStage = createStage;
            UpdateStage = updateStage;
            DeleteStage = deleteStage;
        }

        /// <summary>Starts when a record is created (<c>triggeroncreate</c>).</summary>
        public bool OnCreate { get; }
        /// <summary>Starts when a record is deleted (<c>triggerondelete</c>).</summary>
        public bool OnDelete { get; }
        /// <summary>Starts when a record is updated (see <see cref="UpdateAttributes"/>).</summary>
        public bool OnUpdate { get; }

        /// <summary>Columns watched by the Update trigger; empty means every column.</summary>
        public IReadOnlyList<string> UpdateAttributes { get; }

        /// <summary>Can be started on demand by a user (<c>ondemand</c>).</summary>
        public bool OnDemand { get; }
        /// <summary>Can be started as a child workflow (<c>subprocess</c>).</summary>
        public bool AsChildWorkflow { get; }
        /// <summary>Stage of the Create trigger of a real-time workflow (<c>createstage</c>).</summary>
        public WorkflowStage CreateStage { get; }
        /// <summary>Stage of the Update trigger of a real-time workflow (<c>updatestage</c>).</summary>
        public WorkflowStage UpdateStage { get; }
        /// <summary>Stage of the Delete trigger of a real-time workflow (<c>deletestage</c>).</summary>
        public WorkflowStage DeleteStage { get; }

        /// <summary>True when the workflow starts on a record event (Create, Update or Delete).</summary>
        public bool IsAutomatic => OnCreate || OnUpdate || OnDelete;

        /// <summary>
        /// Reads the trigger columns. <c>triggeronupdateattributelist</c>: null means no Update trigger, a comma separated
        /// list (possibly empty) means an Update trigger on those columns. Missing stages take the platform defaults.
        /// </summary>
        public static WorkflowTrigger FromColumns(
            bool triggerOnCreate,
            bool triggerOnDelete,
            string? triggerOnUpdateAttributeList,
            bool onDemand = false,
            bool subprocess = false,
            int? createStage = null,
            int? updateStage = null,
            int? deleteStage = null)
        {
            var attributes = (triggerOnUpdateAttributeList ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim().ToLowerInvariant())
                .Where(a => a.Length > 0);
            return new WorkflowTrigger(
                triggerOnCreate,
                triggerOnDelete,
                triggerOnUpdateAttributeList != null,
                attributes,
                onDemand,
                subprocess,
                Stage(createStage, WorkflowStage.PostOperation),
                Stage(updateStage, WorkflowStage.PostOperation),
                Stage(deleteStage, WorkflowStage.PreOperation));
        }

        /// <inheritdoc />
        public override string ToString()
        {
            var parts = new List<string>();
            if (OnCreate) parts.Add("Create");
            if (OnUpdate) parts.Add(UpdateAttributes.Count == 0 ? "Update" : "Update (" + string.Join(", ", UpdateAttributes) + ")");
            if (OnDelete) parts.Add("Delete");
            if (OnDemand) parts.Add("On demand");
            if (AsChildWorkflow) parts.Add("Child");
            return parts.Count == 0 ? "None" : string.Join(", ", parts);
        }

        private static WorkflowStage Stage(int? value, WorkflowStage fallback) =>
            value == (int)WorkflowStage.PreOperation ? WorkflowStage.PreOperation
            : value == (int)WorkflowStage.PostOperation ? WorkflowStage.PostOperation
            : fallback;
    }
}

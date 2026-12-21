using System;
using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>Neutral model of a classic workflow: its context (table, trigger, mode) and its ordered steps.</summary>
    public sealed class WorkflowModel
    {
        /// <summary>Creates the model of a workflow; <paramref name="parseError"/> is set when its XAML could not be read.</summary>
        public WorkflowModel(
            Guid id,
            string name,
            string primaryEntity,
            WorkflowMode mode,
            WorkflowScope scope,
            WorkflowRunAs runAs,
            WorkflowTrigger trigger,
            IEnumerable<Step> steps,
            string? parseError = null)
        {
            Id = id;
            Name = name;
            PrimaryEntity = primaryEntity;
            Mode = mode;
            Scope = scope;
            RunAs = runAs;
            Trigger = trigger;
            Steps = steps.ToList();
            ParseError = parseError;
        }

        /// <summary>Id of the <c>workflow</c> record.</summary>
        public Guid Id { get; }
        /// <summary>Name of the workflow.</summary>
        public string Name { get; }
        /// <summary>Logical name of the table the workflow runs on (<c>primaryentity</c>).</summary>
        public string PrimaryEntity { get; }
        /// <summary>Background or real-time.</summary>
        public WorkflowMode Mode { get; }
        /// <summary>Records the automatic triggers apply to.</summary>
        public WorkflowScope Scope { get; }
        /// <summary>User whose privileges the workflow runs with.</summary>
        public WorkflowRunAs RunAs { get; }
        /// <summary>When the workflow starts.</summary>
        public WorkflowTrigger Trigger { get; }
        /// <summary>Top-level steps in designer order; nested steps are in <see cref="Step.Children"/>.</summary>
        public IReadOnlyList<Step> Steps { get; }

        /// <summary>Why the XAML could not be read at all (the step list is then empty).</summary>
        public string? ParseError { get; }

        /// <summary>Every step, depth first, in designer order.</summary>
        public IEnumerable<Step> AllSteps => Flatten(Steps);

        private static IEnumerable<Step> Flatten(IEnumerable<Step> steps)
        {
            foreach (var step in steps)
            {
                yield return step;
                foreach (var child in Flatten(step.Children))
                    yield return child;
            }
        }
    }
}

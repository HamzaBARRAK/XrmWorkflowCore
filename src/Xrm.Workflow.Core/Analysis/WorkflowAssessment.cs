using System.Collections.Generic;
using System.Linq;

namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>What a classic workflow should become.</summary>
    public enum RecommendedTarget
    {
        /// <summary>An automated cloud flow (Dataverse trigger).</summary>
        CloudFlow,

        /// <summary>A child flow, started by other flows.</summary>
        ChildFlow,

        /// <summary>An instant flow, started on demand.</summary>
        InstantFlow,

        /// <summary>A plug-in: real-time workflows must keep running in the transaction.</summary>
        Plugin,

        /// <summary>To redesign before any migration.</summary>
        Redesign,

        /// <summary>To deactivate rather than migrate: no run over the period.</summary>
        Deactivate,
    }

    /// <summary>Why the target was chosen. Each value has a stable code in <see cref="ReasonCodes"/>.</summary>
    public enum TargetReason
    {
        /// <summary><see cref="ReasonCodes.TargetNoRecentRuns"/>.</summary>
        NoRecentRuns,

        /// <summary><see cref="ReasonCodes.TargetRedesignLevel"/>.</summary>
        RedesignLevel,

        /// <summary><see cref="ReasonCodes.TargetRealTime"/>.</summary>
        RealTime,

        /// <summary><see cref="ReasonCodes.TargetChildWorkflowOnly"/>.</summary>
        ChildWorkflowOnly,

        /// <summary><see cref="ReasonCodes.TargetOnDemandOnly"/>.</summary>
        OnDemandOnly,

        /// <summary><see cref="ReasonCodes.TargetAutomaticTrigger"/>.</summary>
        AutomaticTrigger,

        /// <summary><see cref="ReasonCodes.TargetNoTrigger"/>.</summary>
        NoTrigger,
    }

    /// <summary>
    /// Verdict on one workflow: complexity, recommended target, effort and their reasons. It covers this workflow only: the
    /// child workflows it starts (<see cref="Model.WorkflowModel.ChildWorkflowIds"/>) are assessed on their own, and their
    /// effort is not included in <see cref="EffortDays"/>.
    /// </summary>
    public sealed class WorkflowAssessment
    {
        internal WorkflowAssessment(
            ComplexityResult complexity,
            RecommendedTarget target,
            AnalysisReason targetReason,
            TargetReason targetReasonKind,
            WorkflowUsage usage,
            double effortDays,
            AnalysisVersion version)
        {
            Complexity = complexity;
            Target = target;
            TargetReason = targetReasonKind;
            Usage = usage;
            EffortDays = effortDays;
            Version = version;
            Reasons = complexity.Reasons.Concat(new[] { targetReason }).ToList();
        }

        /// <summary>Score, level and their details.</summary>
        public ComplexityResult Complexity { get; }

        /// <summary>Recommended target.</summary>
        public RecommendedTarget Target { get; }

        /// <summary>Why <see cref="Target"/> was chosen; its code is the last item of <see cref="Reasons"/>.</summary>
        public TargetReason TargetReason { get; }

        /// <summary>Run history the target was chosen with (<see cref="WorkflowUsage.Unknown"/> when none was given, and for real-time workflows).</summary>
        public WorkflowUsage Usage { get; }

        /// <summary>Indicative effort of this workflow, in days, from its level; child workflows are not included.</summary>
        public double EffortDays { get; }

        /// <summary>Package version, rules version and settings of the analysis.</summary>
        public AnalysisVersion Version { get; }

        /// <summary>Every reason of the verdict: those of <see cref="ComplexityResult.Reasons"/>, then the reason of the target.</summary>
        public IReadOnlyList<AnalysisReason> Reasons { get; }
    }
}

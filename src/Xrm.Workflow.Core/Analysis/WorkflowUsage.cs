using System;

namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>How much the run history of a workflow can be trusted.</summary>
    public enum UsageStatus
    {
        /// <summary>History not read, or not available (a real-time workflow creates no system job).</summary>
        Unknown,

        /// <summary>History read in full: <see cref="WorkflowUsage.RecentRuns"/> is exact.</summary>
        Known,

        /// <summary>A count hit the platform limit (50,000 rows): <see cref="WorkflowUsage.RecentRuns"/> is a lower bound.</summary>
        Truncated,

        /// <summary>Completed system jobs are deleted (<c>asyncautodelete</c>): runs may be missing from the history.</summary>
        Purged,
    }

    /// <summary>
    /// Run history of a workflow, given by the caller (the analysis never reads Dataverse). Only a <see cref="UsageStatus.Known"/>
    /// history with no run can lead to the target Deactivate: unknown, truncated and purged histories never do.
    /// </summary>
    public sealed class WorkflowUsage
    {
        private WorkflowUsage(UsageStatus status, bool isActivated, int? recentRuns)
        {
            if (recentRuns < 0) throw new ArgumentOutOfRangeException(nameof(recentRuns), "A number of runs cannot be negative.");
            Status = status;
            IsActivated = isActivated;
            RecentRuns = recentRuns;
        }

        /// <summary>History not read or not available.</summary>
        public static WorkflowUsage Unknown { get; } = new WorkflowUsage(UsageStatus.Unknown, false, null);

        /// <summary>Complete history: <paramref name="recentRuns"/> runs over the last <see cref="AnalysisSettings.UnusedAfterDays"/> days.</summary>
        /// <param name="isActivated">True when the workflow is activated (<c>statecode</c> = 1).</param>
        /// <param name="recentRuns">Runs (system jobs) started over the period, all activations included.</param>
        public static WorkflowUsage Known(bool isActivated, int recentRuns) => new WorkflowUsage(UsageStatus.Known, isActivated, recentRuns);

        /// <summary>History whose count hit the platform limit: <paramref name="recentRuns"/> is a lower bound.</summary>
        /// <param name="isActivated">True when the workflow is activated (<c>statecode</c> = 1).</param>
        /// <param name="recentRuns">Runs counted over the period, at least this many.</param>
        public static WorkflowUsage Truncated(bool isActivated, int recentRuns) => new WorkflowUsage(UsageStatus.Truncated, isActivated, recentRuns);

        /// <summary>History of a workflow whose completed system jobs are deleted.</summary>
        /// <param name="isActivated">True when the workflow is activated (<c>statecode</c> = 1).</param>
        /// <param name="recentRuns">Runs still found over the period.</param>
        public static WorkflowUsage Purged(bool isActivated, int recentRuns) => new WorkflowUsage(UsageStatus.Purged, isActivated, recentRuns);

        /// <summary>How much <see cref="RecentRuns"/> can be trusted.</summary>
        public UsageStatus Status { get; }

        /// <summary>True when the workflow is activated; false when unknown.</summary>
        public bool IsActivated { get; }

        /// <summary>Runs over the last <see cref="AnalysisSettings.UnusedAfterDays"/> days; null when <see cref="Status"/> is Unknown.</summary>
        public int? RecentRuns { get; }

        /// <inheritdoc />
        public override string ToString() => Status == UsageStatus.Unknown ? "Unknown" : Status + ": " + RecentRuns + " runs" + (IsActivated ? string.Empty : " (not activated)");
    }
}

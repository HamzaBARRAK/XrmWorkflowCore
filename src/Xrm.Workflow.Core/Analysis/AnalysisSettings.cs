namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>
    /// Weights, level thresholds and indicative effort of the complexity analysis. The defaults are those of Dataverse
    /// Workflow Migrator. The class can be serialized (public setters, parameterless constructor); a
    /// <see cref="ComplexityAnalyzer"/> works on its own copy, so changing an instance afterwards never changes its verdicts.
    /// </summary>
    public sealed class AnalysisSettings
    {
        /// <summary>Points per automatic step: create, update, assign, change status, stop, send e-mail without a template.</summary>
        public int AutomaticStep { get; set; } = 1;

        /// <summary>Points per branch of a Check condition (If, Otherwise if, Otherwise).</summary>
        public int ConditionBranch { get; set; } = 2;

        /// <summary>Points per nesting level of conditions and waits beyond the first.</summary>
        public int NestingLevel { get; set; } = 3;

        /// <summary>Points per distinct related record read or written (one lookup of the primary record).</summary>
        public int RelatedRecord { get; set; } = 2;

        /// <summary>Points per e-mail sent from a template.</summary>
        public int EmailTemplate { get; set; } = 3;

        /// <summary>Points per wait for a duration or until a date.</summary>
        public int WaitTimeout { get; set; } = 3;

        /// <summary>Points per wait until a condition becomes true.</summary>
        public int WaitCondition { get; set; } = 8;

        /// <summary>Points per child workflow started.</summary>
        public int ChildWorkflow { get; set; } = 4;

        /// <summary>Points per custom workflow activity.</summary>
        public int CustomActivity { get; set; } = 10;

        /// <summary>Points per "Perform action" step (action or Custom API).</summary>
        public int ActionCall { get; set; } = 4;

        /// <summary>Points added once for a real-time workflow.</summary>
        public int RealTime { get; set; } = 5;

        /// <summary>Points per activity the parser does not recognise.</summary>
        public int UnknownStep { get; set; } = 5;

        /// <summary>Highest score of the <see cref="ComplexityLevel.Simple"/> level.</summary>
        public int SimpleMax { get; set; } = 10;

        /// <summary>Highest score of the <see cref="ComplexityLevel.Medium"/> level.</summary>
        public int MediumMax { get; set; } = 25;

        /// <summary>Highest score of the <see cref="ComplexityLevel.Complex"/> level; above it, <see cref="ComplexityLevel.Redesign"/>.</summary>
        public int ComplexMax { get; set; } = 50;

        /// <summary>Indicative effort, in days, of a <see cref="ComplexityLevel.Simple"/> workflow.</summary>
        public double SimpleDays { get; set; } = 0.25;

        /// <summary>Indicative effort, in days, of a <see cref="ComplexityLevel.Medium"/> workflow.</summary>
        public double MediumDays { get; set; } = 0.5;

        /// <summary>Indicative effort, in days, of a <see cref="ComplexityLevel.Complex"/> workflow.</summary>
        public double ComplexDays { get; set; } = 1.5;

        /// <summary>Indicative effort, in days, of a <see cref="ComplexityLevel.Redesign"/> workflow (design workshop included).</summary>
        public double RedesignDays { get; set; } = 3;

        /// <summary>
        /// Period, in days, over which <see cref="WorkflowUsage.RecentRuns"/> is counted by the caller. An activated workflow
        /// with an automatic trigger and no run over this period is proposed for deactivation.
        /// </summary>
        public int UnusedAfterDays { get; set; } = 90;

        /// <summary>Copy of these settings.</summary>
        public AnalysisSettings Clone() => (AnalysisSettings)MemberwiseClone();
    }
}

using System.Collections.Generic;
using System.Linq;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>Complexity level of a workflow, from its score.</summary>
    public enum ComplexityLevel
    {
        /// <summary>Score up to <see cref="AnalysisSettings.SimpleMax"/>.</summary>
        Simple,

        /// <summary>Score up to <see cref="AnalysisSettings.MediumMax"/>.</summary>
        Medium,

        /// <summary>Score up to <see cref="AnalysisSettings.ComplexMax"/>.</summary>
        Complex,

        /// <summary>Score above <see cref="AnalysisSettings.ComplexMax"/>, or a reason in <see cref="ComplexityResult.RedesignReasons"/>.</summary>
        Redesign,
    }

    /// <summary>What a line of the score counts. Each factor has a stable code in <see cref="ReasonCodes"/>.</summary>
    public enum ScoreFactor
    {
        /// <summary><see cref="ReasonCodes.AutomaticStep"/>.</summary>
        AutomaticStep,

        /// <summary><see cref="ReasonCodes.ConditionBranch"/>.</summary>
        ConditionBranch,

        /// <summary><see cref="ReasonCodes.NestingLevel"/>.</summary>
        NestingLevel,

        /// <summary><see cref="ReasonCodes.RelatedRecord"/>.</summary>
        RelatedRecord,

        /// <summary><see cref="ReasonCodes.EmailTemplate"/>.</summary>
        EmailTemplate,

        /// <summary><see cref="ReasonCodes.WaitTimeout"/>.</summary>
        WaitTimeout,

        /// <summary><see cref="ReasonCodes.WaitCondition"/>.</summary>
        WaitCondition,

        /// <summary><see cref="ReasonCodes.ChildWorkflow"/>.</summary>
        ChildWorkflow,

        /// <summary><see cref="ReasonCodes.CustomActivity"/>.</summary>
        CustomActivity,

        /// <summary><see cref="ReasonCodes.ActionCall"/>.</summary>
        ActionCall,

        /// <summary><see cref="ReasonCodes.UnknownActivity"/>.</summary>
        UnknownStep,

        /// <summary><see cref="ReasonCodes.RealTime"/>.</summary>
        RealTime,
    }

    /// <summary>Why the level is Redesign whatever the score.</summary>
    public enum RedesignReason
    {
        /// <summary>The XAML could not be read (<see cref="WorkflowModel.ParseError"/>).</summary>
        UnreadableXaml,
    }

    /// <summary>One line of the score breakdown: what was found, how many times, for how many points.</summary>
    public sealed class ScoreItem
    {
        internal ScoreItem(ScoreFactor factor, string code, string label, int count, int points, IEnumerable<Step> steps, IEnumerable<string> lookups)
        {
            Factor = factor;
            Code = code;
            Label = label;
            Count = count;
            Points = points;
            Steps = steps.ToList();
            Lookups = lookups.ToList();
        }

        /// <summary>What the line counts.</summary>
        public ScoreFactor Factor { get; }

        /// <summary>Stable code of <see cref="Factor"/> (see <see cref="ReasonCodes"/>).</summary>
        public string Code { get; }

        /// <summary>English label ("Custom workflow activities"), the same as in Dataverse Workflow Migrator.</summary>
        public string Label { get; }

        /// <summary>Number of elements found.</summary>
        public int Count { get; }

        /// <summary><see cref="Count"/> times the weight of the factor.</summary>
        public int Points { get; }

        /// <summary>Steps counted, in designer order; empty for <see cref="ScoreFactor.NestingLevel"/>, <see cref="ScoreFactor.RelatedRecord"/> and <see cref="ScoreFactor.RealTime"/>.</summary>
        public IReadOnlyList<Step> Steps { get; }

        /// <summary>Lookup columns of the primary record counted by <see cref="ScoreFactor.RelatedRecord"/>; empty for the other factors.</summary>
        public IReadOnlyList<string> Lookups { get; }

        /// <inheritdoc />
        public override string ToString() => Label + " x " + Count + " = " + Points;
    }

    /// <summary>Score and level of one workflow, with the details that explain them.</summary>
    public sealed class ComplexityResult
    {
        internal ComplexityResult(
            int score,
            ComplexityLevel level,
            IEnumerable<ScoreItem> items,
            IEnumerable<RedesignReason> redesignReasons,
            string? redesignMessage,
            IEnumerable<AnalysisReason> reasons)
        {
            Score = score;
            Level = level;
            Items = items.ToList();
            RedesignReasons = redesignReasons.ToList();
            RedesignMessage = redesignMessage;
            Reasons = reasons.ToList();
        }

        /// <summary>Sum of the points of <see cref="Items"/>; 0 when the XAML could not be read.</summary>
        public int Score { get; }

        /// <summary>Level from the score and the thresholds, or Redesign when <see cref="RedesignReasons"/> is not empty.</summary>
        public ComplexityLevel Level { get; }

        /// <summary>Score lines with at least one element, in a fixed order.</summary>
        public IReadOnlyList<ScoreItem> Items { get; }

        /// <summary>Why the level is Redesign whatever the score; empty in general.</summary>
        public IReadOnlyList<RedesignReason> RedesignReasons { get; }

        /// <summary>English explanation of <see cref="RedesignReasons"/> (the parser error); null when there is none.</summary>
        public string? RedesignMessage { get; }

        /// <summary>
        /// Reasons of the score, one per element found, in designer order: custom activities, actions, waits, child workflows,
        /// e-mail templates, related records, unknown activities, then real-time and unreadable XAML. Automatic steps,
        /// condition branches and nesting are counted in <see cref="Items"/> only.
        /// </summary>
        public IReadOnlyList<AnalysisReason> Reasons { get; }
    }
}

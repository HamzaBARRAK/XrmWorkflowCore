using System;
using System.Linq;
using Xrm.Workflow.Core.Analysis;
using Xrm.Workflow.Core.Model;
using Xunit;

namespace Xrm.Workflow.Core.Tests.Analysis
{
    /// <summary>Cases of the complexity score of Dataverse Workflow Migrator, with the same results.</summary>
    public class ComplexityAnalyzerTests
    {
        private static readonly ComplexityAnalyzer Analyzer = new ComplexityAnalyzer();

        internal static WorkflowModel Synthetic(string file, WorkflowMode mode = WorkflowMode.Background, WorkflowTrigger? trigger = null) =>
            WorkflowModel.FromXaml(Guid.NewGuid(), file, "account", mode, WorkflowScope.Organization, WorkflowRunAs.Owner,
                trigger ?? WorkflowTrigger.FromColumns(true, false, null), Corpus.Read("synthetic/" + file));

        [Fact]
        public void Flat_workflow_with_one_related_record_is_simple()
        {
            var result = Analyzer.Analyze(Synthetic("syn-01-update-create.xaml"));

            // 3 automatic steps (1 point each) + 1 related record (primarycontactid, 2 points).
            Assert.Equal(5, result.Score);
            Assert.Equal(ComplexityLevel.Simple, result.Level);
            Assert.Equal(3, result.Items.Single(i => i.Factor == ScoreFactor.AutomaticStep).Count);
            var related = result.Items.Single(i => i.Factor == ScoreFactor.RelatedRecord);
            Assert.Equal(1, related.Count);
            Assert.Equal(new[] { "primarycontactid" }, related.Lookups);
        }

        [Fact]
        public void Nested_conditions_and_a_child_workflow_are_medium()
        {
            var result = Analyzer.Analyze(Synthetic("syn-02-conditions.xaml"));

            // 4 automatic steps + 4 branches x 2 + 1 nesting level x 3 + 1 child workflow x 4.
            Assert.Equal(19, result.Score);
            Assert.Equal(ComplexityLevel.Medium, result.Level);
        }

        [Fact]
        public void Wait_condition_adds_its_weight_without_forcing_redesign()
        {
            var result = Analyzer.Analyze(Synthetic("syn-03-waits-custom-v5.xaml"));

            Assert.Empty(result.RedesignReasons);
            Assert.Equal(38, result.Score);
            Assert.Equal(ComplexityLevel.Complex, result.Level);
            Assert.Equal(8, result.Items.Single(i => i.Factor == ScoreFactor.WaitCondition).Points);
            Assert.Equal(2, result.Items.Single(i => i.Factor == ScoreFactor.CustomActivity).Count);
            Assert.Equal(1, result.Items.Single(i => i.Factor == ScoreFactor.UnknownStep).Count);
        }

        [Theory]
        [InlineData("syn-01-update-create.xaml", 5, ComplexityLevel.Simple, "Automatic steps x 3 = 3|Related records read x 1 = 2")]
        [InlineData("syn-02-conditions.xaml", 19, ComplexityLevel.Medium, "Automatic steps x 4 = 4|Condition branches x 4 = 8|Nesting levels beyond the first x 1 = 3|Child workflows x 1 = 4")]
        [InlineData("syn-03-waits-custom-v5.xaml", 38, ComplexityLevel.Complex, "Automatic steps x 2 = 2|Waits (timeout) x 1 = 3|Wait conditions x 1 = 8|Custom workflow activities x 2 = 20|Unknown activities x 1 = 5")]
        [InlineData("syn-05-action-text-add.xaml", 8, ComplexityLevel.Simple, "Automatic steps x 2 = 2|Condition branches x 1 = 2|Actions called x 1 = 4")]
        [InlineData("syn-06-waits-email-child.xaml", 11, ComplexityLevel.Medium, "Automatic steps x 1 = 1|Waits (timeout) x 2 = 6|Child workflows x 1 = 4")]
        [InlineData("syn-07-assign-template.xaml", 4, ComplexityLevel.Simple, "Automatic steps x 1 = 1|E-mails from a template x 1 = 3")]
        public void Synthetic_corpus_gets_the_score_of_the_migrator(string file, int score, ComplexityLevel level, string items)
        {
            var result = Analyzer.Analyze(Synthetic(file));

            Assert.Equal(score, result.Score);
            Assert.Equal(level, result.Level);
            Assert.Equal(items, string.Join("|", result.Items));
        }

        [Fact]
        public void Real_time_adds_its_weight()
        {
            var background = Analyzer.Analyze(Synthetic("syn-01-update-create.xaml"));
            var realTime = Analyzer.Analyze(Synthetic("syn-01-update-create.xaml", WorkflowMode.RealTime));

            Assert.Equal(background.Score + 5, realTime.Score);
            Assert.Equal(ReasonCodes.RealTime, realTime.Reasons.Last().Code);
        }

        [Fact]
        public void Unreadable_xaml_is_redesign()
        {
            var result = Analyzer.Analyze(Synthetic("syn-04-invalid.xaml"));

            Assert.Equal(ComplexityLevel.Redesign, result.Level);
            Assert.Equal(0, result.Score);
            Assert.Equal(RedesignReason.UnreadableXaml, Assert.Single(result.RedesignReasons));
            Assert.StartsWith("The XAML could not be read: ", result.RedesignMessage);
            Assert.Equal(ReasonCodes.UnreadableXaml, Assert.Single(result.Reasons).Code);
        }

        [Theory]
        [InlineData(10, ComplexityLevel.Simple)]
        [InlineData(11, ComplexityLevel.Medium)]
        [InlineData(25, ComplexityLevel.Medium)]
        [InlineData(26, ComplexityLevel.Complex)]
        [InlineData(50, ComplexityLevel.Complex)]
        [InlineData(51, ComplexityLevel.Redesign)]
        public void Thresholds_follow_the_specification(int automaticSteps, ComplexityLevel expected)
        {
            Assert.Equal(expected, Analyzer.Analyze(StopSteps(automaticSteps)).Level);
        }

        [Fact]
        public void Settings_change_the_weights_and_thresholds()
        {
            var analyzer = new ComplexityAnalyzer(new AnalysisSettings { AutomaticStep = 2, SimpleMax = 3 });

            var result = analyzer.Analyze(StopSteps(2));

            Assert.Equal(4, result.Score);
            Assert.Equal(ComplexityLevel.Medium, result.Level);
        }

        internal static WorkflowModel StopSteps(int count, WorkflowTrigger? trigger = null) =>
            new WorkflowModel(Guid.NewGuid(), "n", "account", WorkflowMode.Background, WorkflowScope.User, WorkflowRunAs.Owner,
                trigger ?? WorkflowTrigger.FromColumns(true, false, null),
                Enumerable.Range(1, count).Select(i => (Step)new StopStep("StopWorkflowStep" + i, null, false, null)));
    }
}

using System;
using System.Linq;
using Xrm.Workflow.Core.Analysis;
using Xrm.Workflow.Core.Model;
using Xunit;
using static Xrm.Workflow.Core.Tests.Analysis.ComplexityAnalyzerTests;

namespace Xrm.Workflow.Core.Tests.Analysis
{
    /// <summary>Recommended target and effort: the cases of the audit of Dataverse Workflow Migrator, and the history states.</summary>
    public class WorkflowAssessmentTests
    {
        private static readonly ComplexityAnalyzer Analyzer = new ComplexityAnalyzer();

        [Fact]
        public void Simple_background_workflow_on_create_targets_a_cloud_flow()
        {
            var assessment = Analyzer.Assess(Synthetic("syn-01-update-create.xaml"), WorkflowUsage.Known(true, 40));

            Assert.Equal(RecommendedTarget.CloudFlow, assessment.Target);
            Assert.Equal(TargetReason.AutomaticTrigger, assessment.TargetReason);
            Assert.Equal(ReasonCodes.TargetAutomaticTrigger, assessment.Reasons.Last().Code);
            Assert.Equal(0.25, assessment.EffortDays);
        }

        [Fact]
        public void Workflow_without_runs_over_the_period_is_proposed_for_deactivation()
        {
            var assessment = Analyzer.Assess(Synthetic("syn-01-update-create.xaml"), WorkflowUsage.Known(true, 0));

            Assert.Equal(RecommendedTarget.Deactivate, assessment.Target);
            Assert.Equal(ReasonCodes.TargetNoRecentRuns, assessment.Reasons.Last().Code);
        }

        [Fact]
        public void Unknown_truncated_and_purged_histories_never_lead_to_deactivation()
        {
            var model = Synthetic("syn-01-update-create.xaml");

            Assert.Equal(RecommendedTarget.CloudFlow, Analyzer.Assess(model).Target);
            Assert.Equal(RecommendedTarget.CloudFlow, Analyzer.Assess(model, WorkflowUsage.Unknown).Target);
            Assert.Equal(RecommendedTarget.CloudFlow, Analyzer.Assess(model, WorkflowUsage.Truncated(true, 0)).Target);
            Assert.Equal(RecommendedTarget.CloudFlow, Analyzer.Assess(model, WorkflowUsage.Purged(true, 0)).Target);
        }

        [Fact]
        public void Draft_or_on_demand_workflows_without_runs_are_not_proposed_for_deactivation()
        {
            Assert.Equal(RecommendedTarget.CloudFlow, Analyzer.Assess(Synthetic("syn-01-update-create.xaml"), WorkflowUsage.Known(false, 0)).Target);

            var onDemand = Synthetic("syn-01-update-create.xaml", trigger: WorkflowTrigger.FromColumns(false, false, null, onDemand: true));
            Assert.Equal(RecommendedTarget.InstantFlow, Analyzer.Assess(onDemand, WorkflowUsage.Known(true, 0)).Target);
        }

        [Fact]
        public void Real_time_workflow_targets_a_plugin_and_its_history_is_unknown()
        {
            var assessment = Analyzer.Assess(Synthetic("syn-01-update-create.xaml", WorkflowMode.RealTime), WorkflowUsage.Known(true, 0));

            Assert.Equal(RecommendedTarget.Plugin, assessment.Target);
            Assert.Equal(TargetReason.RealTime, assessment.TargetReason);
            Assert.Equal(UsageStatus.Unknown, assessment.Usage.Status);
        }

        [Fact]
        public void On_demand_only_workflow_targets_an_instant_flow()
        {
            var model = Synthetic("syn-01-update-create.xaml", trigger: WorkflowTrigger.FromColumns(false, false, null, onDemand: true));

            Assert.Equal(RecommendedTarget.InstantFlow, Analyzer.Assess(model).Target);
        }

        [Fact]
        public void Child_only_workflow_targets_a_child_flow_even_when_also_on_demand()
        {
            var model = Synthetic("syn-01-update-create.xaml", trigger: WorkflowTrigger.FromColumns(false, false, null, onDemand: true, subprocess: true));

            Assert.Equal(RecommendedTarget.ChildFlow, Analyzer.Assess(model).Target);
            Assert.Equal(ReasonCodes.TargetChildWorkflowOnly, Analyzer.Assess(model).Reasons.Last().Code);
        }

        [Fact]
        public void Workflow_without_trigger_targets_a_cloud_flow()
        {
            var assessment = Analyzer.Assess(StopSteps(1, WorkflowTrigger.FromColumns(false, false, null)));

            Assert.Equal(RecommendedTarget.CloudFlow, assessment.Target);
            Assert.Equal(TargetReason.NoTrigger, assessment.TargetReason);
        }

        [Fact]
        public void Redesign_level_comes_before_the_trigger_and_the_mode()
        {
            var assessment = Analyzer.Assess(StopSteps(51), WorkflowUsage.Known(true, 3));

            Assert.Equal(RecommendedTarget.Redesign, assessment.Target);
            Assert.Equal(3.0, assessment.EffortDays);
        }

        [Fact]
        public void Effort_follows_the_level()
        {
            // As in the migrator: Medium (syn-02) 0.5 day, Complex (syn-03) 1.5 days.
            Assert.Equal(0.5, Analyzer.Assess(Synthetic("syn-02-conditions.xaml")).EffortDays);
            Assert.Equal(1.5, Analyzer.Assess(Synthetic("syn-03-waits-custom-v5.xaml")).EffortDays);
        }

        [Fact]
        public void Effort_of_a_parent_does_not_include_its_child_workflow()
        {
            // syn-02 starts a child workflow: its effort is the one of its own level, the child counts only as a score line.
            var assessment = Analyzer.Assess(Synthetic("syn-02-conditions.xaml"));

            Assert.Equal(ComplexityLevel.Medium, assessment.Complexity.Level);
            Assert.Equal(new AnalysisSettings().MediumDays, assessment.EffortDays);
            Assert.Single(Synthetic("syn-02-conditions.xaml").ChildWorkflowIds);
        }

        [Fact]
        public void Negative_run_count_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WorkflowUsage.Known(true, -1));
        }
    }
}

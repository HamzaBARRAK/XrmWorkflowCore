using System;
using System.Linq;
using Xrm.Workflow.Core.Analysis;
using Xunit;

namespace Xrm.Workflow.Core.Tests.Analysis
{
    /// <summary>
    /// The WMREF reference workflows (corpus/reference) get the verdicts of Dataverse Workflow Migrator 1.2026.12.21, computed
    /// by its own code on the same files, with their run history and without it.
    /// </summary>
    public class ReferenceWorkflowTests
    {
        private static readonly ComplexityAnalyzer Analyzer = new ComplexityAnalyzer();

        [Theory]
        [InlineData("wmref-01-account-create-follow-up-task", ComplexityLevel.Simple, 1, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-02-account-phone-change-update-self", ComplexityLevel.Simple, 1, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-05-account-industry-assign", ComplexityLevel.Simple, 1, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-06-account-fax-deactivate", ComplexityLevel.Simple, 1, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-07-account-credit-hold-categorize", ComplexityLevel.Simple, 7, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 3 = 3|Condition branches x 2 = 4")]
        [InlineData("wmref-09-account-contact-welcome-email", ComplexityLevel.Simple, 1, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-10-account-e-mail-template-email", ComplexityLevel.Simple, 3, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "E-mails from a template x 1 = 3")]
        [InlineData("wmref-11-account-create-timed-waits", ComplexityLevel.Medium, 11, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.5, "Automatic steps x 2 = 2|Nesting levels beyond the first x 1 = 3|Waits (timeout) x 2 = 6")]
        [InlineData("wmref-12-account-create-wait-for-credit-hold", ComplexityLevel.Simple, 9, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1|Wait conditions x 1 = 8")]
        [InlineData("wmref-13a-account-child-owner-review-task", ComplexityLevel.Simple, 1, RecommendedTarget.ChildFlow, RecommendedTarget.ChildFlow, 0.25, "Automatic steps x 1 = 1")]
        [InlineData("wmref-13b-account-website-start-child", ComplexityLevel.Simple, 4, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Child workflows x 1 = 4")]
        [InlineData("wmref-14-account-name-stop-workflow", ComplexityLevel.Simple, 3, RecommendedTarget.CloudFlow, RecommendedTarget.CloudFlow, 0.25, "Automatic steps x 1 = 1|Condition branches x 1 = 2")]
        [InlineData("wmref-15-account-real-time-renamed", ComplexityLevel.Simple, 6, RecommendedTarget.Plugin, RecommendedTarget.Plugin, 0.25, "Automatic steps x 1 = 1|Real-time workflow x 1 = 5")]
        [InlineData("wmref-18-account-on-demand-verify", ComplexityLevel.Simple, 1, RecommendedTarget.InstantFlow, RecommendedTarget.InstantFlow, 0.25, "Automatic steps x 1 = 1")]
        public void Reference_workflow_gets_the_verdict_of_the_migrator(
            string file, ComplexityLevel level, int score, RecommendedTarget target, RecommendedTarget targetWithoutHistory, double effortDays, string items)
        {
            var workflow = ReferenceWorkflow.Read(file);
            var model = workflow.Model();

            var assessment = Analyzer.Assess(model, workflow.Usage());

            Assert.Null(model.ParseError);
            Assert.Equal(level, assessment.Complexity.Level);
            Assert.Equal(score, assessment.Complexity.Score);
            Assert.Equal(items, string.Join("|", assessment.Complexity.Items));
            Assert.Equal(target, assessment.Target);
            Assert.Equal(targetWithoutHistory, Analyzer.Assess(model).Target);
            Assert.Equal(effortDays, assessment.EffortDays);
        }

        [Fact]
        public void Parent_exposes_its_child_workflow_and_the_child_is_assessed_on_its_own()
        {
            var parent = ReferenceWorkflow.Read("wmref-13b-account-website-start-child").Model();
            var child = ReferenceWorkflow.Read("wmref-13a-account-child-owner-review-task").Model();

            Assert.Equal(new[] { child.Id }, parent.ChildWorkflowIds);
            var reason = Analyzer.Assess(parent).Reasons.Single(r => r.Code == ReasonCodes.ChildWorkflow);
            Assert.Equal(child.Id.ToString("D"), reason.Value);
            Assert.Equal("ChildWorkflowStep1", reason.StepId);
            Assert.Empty(child.ChildWorkflowIds);
        }

        [Fact]
        public void Reasons_name_the_template_and_the_wait()
        {
            var template = Analyzer.Assess(ReferenceWorkflow.Read("wmref-10-account-e-mail-template-email").Model());
            Assert.Equal("a0000000-0000-0000-0000-000000000003", template.Reasons.Single(r => r.Code == ReasonCodes.EmailTemplate).Value);

            var wait = Analyzer.Assess(ReferenceWorkflow.Read("wmref-12-account-create-wait-for-credit-hold").Model());
            Assert.Single(wait.Reasons, r => r.Code == ReasonCodes.WaitCondition);
        }

        [Fact]
        public void Every_reference_workflow_with_a_history_is_read_as_the_migrator_reads_it()
        {
            // WMREF-05 and WMREF-10 are drafts made in the designer, with asyncautodelete: purged history, never Deactivate.
            Assert.Equal(UsageStatus.Purged, ReferenceWorkflow.Read("wmref-05-account-industry-assign").Usage().Status);
            Assert.Equal(UsageStatus.Unknown, ReferenceWorkflow.Read("wmref-15-account-real-time-renamed").Usage().Status);
            Assert.Equal(UsageStatus.Known, ReferenceWorkflow.Read("wmref-01-account-create-follow-up-task").Usage().Status);
        }
    }
}

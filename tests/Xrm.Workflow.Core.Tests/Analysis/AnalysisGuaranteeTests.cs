using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using Xrm.Workflow.Core.Analysis;
using Xrm.Workflow.Core.Model;
using Xunit;
using static Xrm.Workflow.Core.Tests.Analysis.ComplexityAnalyzerTests;

namespace Xrm.Workflow.Core.Tests.Analysis
{
    /// <summary>What callers that store verdicts rely on: stable codes, a version of the analysis, determinism, no exception.</summary>
    public class AnalysisGuaranteeTests
    {
        [Fact]
        public void Reason_codes_never_change()
        {
            var codes = typeof(ReasonCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
                .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!);

            // A code may be added; an existing code must never be renamed or removed.
            var frozen = new[]
            {
                ("AutomaticStep", "automatic_step"), ("ConditionBranch", "condition_branch"), ("NestingLevel", "nesting_level"),
                ("RelatedRecord", "related_record"), ("EmailTemplate", "email_template"), ("WaitTimeout", "wait_timeout"),
                ("WaitCondition", "wait_condition"), ("ChildWorkflow", "child_workflow"), ("CustomActivity", "custom_activity"),
                ("ActionCall", "action_call"), ("UnknownActivity", "unknown_activity"), ("RealTime", "real_time"),
                ("UnreadableXaml", "unreadable_xaml"), ("TargetNoRecentRuns", "target_no_recent_runs"),
                ("TargetRedesignLevel", "target_redesign_level"), ("TargetRealTime", "target_real_time"),
                ("TargetChildWorkflowOnly", "target_child_workflow_only"), ("TargetOnDemandOnly", "target_on_demand_only"),
                ("TargetAutomaticTrigger", "target_automatic_trigger"), ("TargetNoTrigger", "target_no_trigger"),
            };
            foreach (var (name, code) in frozen) Assert.Equal(code, codes[name]);
            Assert.Equal(codes.Count, codes.Values.Distinct().Count());
        }

        [Fact]
        public void Every_score_factor_has_its_code()
        {
            var analyzer = new ComplexityAnalyzer();
            var items = new[] { "syn-01-update-create.xaml", "syn-02-conditions.xaml", "syn-03-waits-custom-v5.xaml", "syn-05-action-text-add.xaml", "syn-07-assign-template.xaml" }
                .SelectMany(f => analyzer.Analyze(Synthetic(f)).Items)
                .Concat(analyzer.Analyze(Synthetic("syn-01-update-create.xaml", WorkflowMode.RealTime)).Items);

            var codes = items.GroupBy(i => i.Factor).ToDictionary(g => g.Key, g => g.Select(i => i.Code).Distinct().Single());

            Assert.Equal(Enum.GetValues(typeof(ScoreFactor)).Length, codes.Count);
            Assert.Equal(ReasonCodes.UnknownActivity, codes[ScoreFactor.UnknownStep]);
            Assert.Equal(ReasonCodes.CustomActivity, codes[ScoreFactor.CustomActivity]);
        }

        [Fact]
        public void Reasons_carry_their_values()
        {
            var reasons = new ComplexityAnalyzer().Analyze(Synthetic("syn-03-waits-custom-v5.xaml")).Reasons;

            Assert.All(reasons.Where(r => r.Code == ReasonCodes.CustomActivity), r =>
            {
                Assert.False(string.IsNullOrEmpty(r.Value));
                Assert.False(string.IsNullOrEmpty(r.StepId));
            });
            Assert.Equal(2, reasons.Count(r => r.Code == ReasonCodes.CustomActivity));
            Assert.Single(reasons, r => r.Code == ReasonCodes.WaitCondition);
            Assert.Single(reasons, r => r.Code == ReasonCodes.WaitTimeout);
            Assert.Equal("SomethingNew", reasons.Single(r => r.Code == ReasonCodes.UnknownActivity).Value);
            Assert.Equal("WMRef.Activities.CalculateDiscount", reasons.First(r => r.Code == ReasonCodes.CustomActivity).Value);
        }

        [Fact]
        public void Version_gives_the_package_the_rules_and_the_settings()
        {
            var version = new ComplexityAnalyzer().Assess(Synthetic("syn-01-update-create.xaml")).Version;

            Assert.Equal(typeof(ComplexityAnalyzer).Assembly.GetName().Version!.ToString(), version.PackageVersion);
            Assert.Equal(AnalysisVersion.CurrentRulesVersion, version.RulesVersion);
            Assert.Equal("rules=1;weights=1,2,3,2,3,3,8,4,10,4,5,5;levels=10,25,50;effort=0.25,0.5,1.5,3;unused=90", version.Fingerprint);
            Assert.Equal(50, version.Settings.ComplexMax);
        }

        [Fact]
        public void Version_changes_with_the_settings_and_not_after_the_analyzer_is_created()
        {
            var settings = new AnalysisSettings();
            var analyzer = new ComplexityAnalyzer(settings);
            var before = analyzer.Version;

            settings.CustomActivity = 20;
            settings.SimpleDays = 0.3;

            Assert.Equal(before, analyzer.Version);
            Assert.Equal(before, new ComplexityAnalyzer().Version);
            Assert.NotEqual(before, new ComplexityAnalyzer(settings).Version);
            Assert.Contains("effort=0.3,", new ComplexityAnalyzer(settings).Version.Fingerprint);
            Assert.Equal(20, analyzer.Analyze(Synthetic("syn-03-waits-custom-v5.xaml")).Items.Single(i => i.Factor == ScoreFactor.CustomActivity).Points);
        }

        [Fact]
        public void Same_inputs_give_the_same_verdict_whatever_the_culture()
        {
            var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "corpus", "synthetic"), "*.xaml").Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToList();
            string Verdicts()
            {
                var analyzer = new ComplexityAnalyzer(new AnalysisSettings { SimpleDays = 0.75 });
                return string.Join("\n", files.Select(f => Describe(analyzer.Assess(Synthetic(f!), WorkflowUsage.Known(true, 0)))));
            }

            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                var invariant = Verdicts();
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                var french = Verdicts();

                Assert.Equal(invariant, french);
                Assert.Equal(invariant, Verdicts());
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not xml")]
        [InlineData("<Activity><Unclosed></Activity>")]
        public void Unreadable_xaml_never_throws_and_is_redesign(string? xaml)
        {
            var model = WorkflowModel.FromXaml(Guid.NewGuid(), "Broken", "account", WorkflowMode.Background, WorkflowScope.User,
                WorkflowRunAs.Owner, WorkflowTrigger.FromColumns(true, false, null), xaml);

            var assessment = new ComplexityAnalyzer().Assess(model, WorkflowUsage.Known(true, 5));

            Assert.NotNull(model.ParseError);
            Assert.Equal(ComplexityLevel.Redesign, assessment.Complexity.Level);
            Assert.Equal(RecommendedTarget.Redesign, assessment.Target);
            Assert.Equal(new[] { ReasonCodes.UnreadableXaml, ReasonCodes.TargetRedesignLevel }, assessment.Reasons.Select(r => r.Code));
        }

        [Fact]
        public void Library_targets_netstandard_2_0()
        {
            var framework = typeof(ComplexityAnalyzer).Assembly.GetCustomAttribute<TargetFrameworkAttribute>();

            Assert.Equal(".NETStandard,Version=v2.0", framework!.FrameworkName);
        }

        private static string Describe(WorkflowAssessment a) =>
            a.Complexity.Level + ";" + a.Complexity.Score + ";" + a.Target + ";" + a.EffortDays.ToString("R", CultureInfo.InvariantCulture) + ";" + a.Version.Fingerprint
            + ";" + string.Join(",", a.Complexity.Items) + ";" + string.Join(",", a.Reasons.Select(r => r.Code + "=" + r.Value + "@" + r.StepId + ":" + r.Message));
    }
}

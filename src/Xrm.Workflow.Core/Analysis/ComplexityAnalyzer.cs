using System;
using System.Collections.Generic;
using System.Linq;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>
    /// Scores a classic workflow, classifies it and recommends a target, offline: from its model (XAML and metadata) and,
    /// optionally, its run history given by the caller. Deterministic: the same inputs and settings always give the same
    /// verdict. Never throws on an unreadable XAML: its level is Redesign. Thread safe.
    /// </summary>
    public sealed class ComplexityAnalyzer
    {
        private readonly AnalysisSettings _settings;

        /// <summary>Creates an analyzer with the default settings.</summary>
        public ComplexityAnalyzer() : this(new AnalysisSettings())
        {
        }

        /// <summary>Creates an analyzer with a copy of <paramref name="settings"/>.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
        public ComplexityAnalyzer(AnalysisSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _settings = settings.Clone();
            Version = new AnalysisVersion(_settings);
        }

        /// <summary>Package version, rules version and settings of this analyzer.</summary>
        public AnalysisVersion Version { get; }

        /// <summary>Score and level of <paramref name="model"/>.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public ComplexityResult Analyze(WorkflowModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.ParseError != null)
            {
                var message = "The XAML could not be read: " + model.ParseError;
                return new ComplexityResult(
                    0,
                    ComplexityLevel.Redesign,
                    Enumerable.Empty<ScoreItem>(),
                    new[] { RedesignReason.UnreadableXaml },
                    message,
                    new[] { new AnalysisReason(ReasonCodes.UnreadableXaml, model.ParseError, null, message) });
            }

            var steps = model.AllSteps.ToList();
            var lookups = RelatedRecords(steps);
            var items = new List<ScoreItem>();
            void Add(ScoreFactor factor, string code, string label, int count, int weight, IEnumerable<Step> counted, IEnumerable<string>? lookupNames = null)
            {
                if (count > 0) items.Add(new ScoreItem(factor, code, label, count, count * weight, counted, lookupNames ?? Enumerable.Empty<string>()));
            }

            var conditions = steps.OfType<ConditionStep>().ToList();
            var waits = steps.OfType<WaitStep>().ToList();
            Add(ScoreFactor.AutomaticStep, ReasonCodes.AutomaticStep, "Automatic steps", steps.Count(IsAutomatic), _settings.AutomaticStep, steps.Where(IsAutomatic));
            Add(ScoreFactor.ConditionBranch, ReasonCodes.ConditionBranch, "Condition branches", conditions.Sum(c => c.Branches.Count), _settings.ConditionBranch, conditions);
            Add(ScoreFactor.NestingLevel, ReasonCodes.NestingLevel, "Nesting levels beyond the first", Math.Max(0, Depth(model.Steps) - 1), _settings.NestingLevel, Enumerable.Empty<Step>());
            Add(ScoreFactor.RelatedRecord, ReasonCodes.RelatedRecord, "Related records read", lookups.Count, _settings.RelatedRecord, Enumerable.Empty<Step>(), lookups.Select(l => l.Lookup));
            AddSteps(ScoreFactor.EmailTemplate, ReasonCodes.EmailTemplate, "E-mails from a template", steps.OfType<SendEmailStep>().Where(e => e.UsesTemplate), _settings.EmailTemplate);
            AddSteps(ScoreFactor.WaitTimeout, ReasonCodes.WaitTimeout, "Waits (timeout)", waits.Where(w => w.IsTimeout), _settings.WaitTimeout);
            AddSteps(ScoreFactor.WaitCondition, ReasonCodes.WaitCondition, "Wait conditions", waits.Where(w => !w.IsTimeout), _settings.WaitCondition);
            AddSteps(ScoreFactor.ChildWorkflow, ReasonCodes.ChildWorkflow, "Child workflows", steps.OfType<ChildWorkflowStep>(), _settings.ChildWorkflow);
            AddSteps(ScoreFactor.CustomActivity, ReasonCodes.CustomActivity, "Custom workflow activities", steps.OfType<CustomActivityStep>(), _settings.CustomActivity);
            AddSteps(ScoreFactor.ActionCall, ReasonCodes.ActionCall, "Actions called", steps.OfType<ActionStep>(), _settings.ActionCall);
            AddSteps(ScoreFactor.UnknownStep, ReasonCodes.UnknownActivity, "Unknown activities", steps.OfType<UnknownStep>(), _settings.UnknownStep);
            if (model.Mode == WorkflowMode.RealTime) Add(ScoreFactor.RealTime, ReasonCodes.RealTime, "Real-time workflow", 1, _settings.RealTime, Enumerable.Empty<Step>());

            void AddSteps(ScoreFactor factor, string code, string label, IEnumerable<Step> counted, int weight)
            {
                var list = counted.ToList();
                Add(factor, code, label, list.Count, weight, list);
            }

            var score = items.Sum(i => i.Points);
            var level = score > _settings.ComplexMax ? ComplexityLevel.Redesign
                : score > _settings.MediumMax ? ComplexityLevel.Complex
                : score > _settings.SimpleMax ? ComplexityLevel.Medium
                : ComplexityLevel.Simple;
            return new ComplexityResult(score, level, items, Enumerable.Empty<RedesignReason>(), null, Reasons(model, steps, lookups));
        }

        /// <summary>
        /// Score, level, recommended target and effort of <paramref name="model"/>. Without <paramref name="usage"/>, the history
        /// is unknown and the target is never Deactivate. The history of a real-time workflow is always unknown (it creates no
        /// system job), whatever <paramref name="usage"/> says.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public WorkflowAssessment Assess(WorkflowModel model, WorkflowUsage? usage = null)
        {
            var complexity = Analyze(model);
            var history = model.Mode == WorkflowMode.RealTime ? WorkflowUsage.Unknown : usage ?? WorkflowUsage.Unknown;

            RecommendedTarget target;
            TargetReason reason;
            string message;
            if (history.Status == UsageStatus.Known && history.IsActivated && model.Trigger.IsAutomatic && history.RecentRuns == 0)
            {
                target = RecommendedTarget.Deactivate;
                reason = TargetReason.NoRecentRuns;
                message = "Activated, started on a record event, and no run over the last " + _settings.UnusedAfterDays + " days: deactivate rather than migrate.";
            }
            else if (complexity.Level == ComplexityLevel.Redesign)
            {
                target = RecommendedTarget.Redesign;
                reason = TargetReason.RedesignLevel;
                message = "The complexity level is Redesign.";
            }
            else if (model.Mode == WorkflowMode.RealTime)
            {
                target = RecommendedTarget.Plugin;
                reason = TargetReason.RealTime;
                message = "Real-time workflow: it runs in the transaction, which a cloud flow cannot do.";
            }
            else if (!model.Trigger.IsAutomatic && model.Trigger.AsChildWorkflow)
            {
                target = RecommendedTarget.ChildFlow;
                reason = TargetReason.ChildWorkflowOnly;
                message = "Only started as a child workflow.";
            }
            else if (!model.Trigger.IsAutomatic && model.Trigger.OnDemand)
            {
                target = RecommendedTarget.InstantFlow;
                reason = TargetReason.OnDemandOnly;
                message = "Only started on demand.";
            }
            else
            {
                target = RecommendedTarget.CloudFlow;
                reason = model.Trigger.IsAutomatic ? TargetReason.AutomaticTrigger : TargetReason.NoTrigger;
                message = model.Trigger.IsAutomatic ? "Started on a record event (" + model.Trigger + ")." : "No trigger.";
            }

            var targetReason = new AnalysisReason(Code(reason), null, null, message);
            return new WorkflowAssessment(complexity, target, targetReason, reason, history, Effort(complexity.Level), Version);
        }

        private double Effort(ComplexityLevel level)
        {
            switch (level)
            {
                case ComplexityLevel.Simple: return _settings.SimpleDays;
                case ComplexityLevel.Medium: return _settings.MediumDays;
                case ComplexityLevel.Complex: return _settings.ComplexDays;
                default: return _settings.RedesignDays;
            }
        }

        private static string Code(TargetReason reason)
        {
            switch (reason)
            {
                case TargetReason.NoRecentRuns: return ReasonCodes.TargetNoRecentRuns;
                case TargetReason.RedesignLevel: return ReasonCodes.TargetRedesignLevel;
                case TargetReason.RealTime: return ReasonCodes.TargetRealTime;
                case TargetReason.ChildWorkflowOnly: return ReasonCodes.TargetChildWorkflowOnly;
                case TargetReason.OnDemandOnly: return ReasonCodes.TargetOnDemandOnly;
                case TargetReason.AutomaticTrigger: return ReasonCodes.TargetAutomaticTrigger;
                default: return ReasonCodes.TargetNoTrigger;
            }
        }

        /// <summary>One reason per element that weighs in the score (automatic steps, branches and nesting aside), in designer order.</summary>
        private static IEnumerable<AnalysisReason> Reasons(WorkflowModel model, IEnumerable<Step> steps, IReadOnlyList<RelatedLookup> lookups)
        {
            var reasons = new List<AnalysisReason>();
            foreach (var step in steps)
            {
                switch (step)
                {
                    case CustomActivityStep custom:
                        reasons.Add(new AnalysisReason(ReasonCodes.CustomActivity, custom.TypeName, step.Id, "Custom workflow activity " + custom.TypeName + "."));
                        break;
                    case ActionStep action:
                        reasons.Add(new AnalysisReason(ReasonCodes.ActionCall, action.MessageName, step.Id, "Perform action " + action.MessageName + "."));
                        break;
                    case WaitStep wait:
                        reasons.Add(wait.IsTimeout
                            ? new AnalysisReason(ReasonCodes.WaitTimeout, null, step.Id, "Wait for a duration or until a date.")
                            : new AnalysisReason(ReasonCodes.WaitCondition, null, step.Id, "Wait until a condition becomes true."));
                        break;
                    case ChildWorkflowStep child:
                        var childId = child.WorkflowId?.ToString("D");
                        reasons.Add(new AnalysisReason(ReasonCodes.ChildWorkflow, childId, step.Id, "Starts the child workflow " + (childId ?? "(id not read)") + "."));
                        break;
                    case SendEmailStep email when email.UsesTemplate:
                        var templateId = email.TemplateId?.ToString("D");
                        reasons.Add(new AnalysisReason(ReasonCodes.EmailTemplate, templateId, step.Id, "Sends an e-mail from the template " + (templateId ?? "(id not read)") + "."));
                        break;
                    case UnknownStep unknown:
                        reasons.Add(new AnalysisReason(ReasonCodes.UnknownActivity, unknown.Activity, step.Id, "Activity not recognised: " + unknown.Activity + "."));
                        break;
                }
                foreach (var lookup in lookups.Where(l => ReferenceEquals(l.FirstStep, step)))
                    reasons.Add(new AnalysisReason(ReasonCodes.RelatedRecord, lookup.Lookup, step.Id, "Reads or writes the related record of " + lookup.Lookup + "."));
            }
            if (model.Mode == WorkflowMode.RealTime)
                reasons.Add(new AnalysisReason(ReasonCodes.RealTime, null, null, "Real-time workflow."));
            return reasons;
        }

        private static bool IsAutomatic(Step step) =>
            step is CreateStep || step is UpdateStep || step is AssignStep || step is SetStateStep || step is StopStep
            || (step is SendEmailStep email && !email.UsesTemplate);

        /// <summary>Nesting depth of conditions and waits: 0 without any, 1 for a flat condition, 2 for a condition inside a branch…</summary>
        private static int Depth(IEnumerable<Step> steps) =>
            steps.Select(s => s is ConditionStep || s is WaitStep ? 1 + Depth(s.Children) : Depth(s.Children)).DefaultIfEmpty(0).Max();

        /// <summary>Distinct lookups of the primary record whose target is read or updated, with the first step using each.</summary>
        private static IReadOnlyList<RelatedLookup> RelatedRecords(IEnumerable<Step> steps)
        {
            var lookups = new List<RelatedLookup>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Use(string? lookup, Step step)
            {
                if (lookup != null && seen.Add(lookup)) lookups.Add(new RelatedLookup(lookup, step));
            }

            foreach (var step in steps)
            {
                foreach (var field in step.Fields.Where(f => f.Record.Kind == RecordKind.Related))
                    Use(field.Record.LookupAttribute, step);
                var record = (step as UpdateStep)?.Record ?? (step as AssignStep)?.Record ?? (step as SetStateStep)?.Record;
                if (record?.Kind == RecordKind.Related) Use(record.LookupAttribute, step);
            }
            return lookups;
        }

        private sealed class RelatedLookup
        {
            public RelatedLookup(string lookup, Step firstStep)
            {
                Lookup = lookup;
                FirstStep = firstStep;
            }

            public string Lookup { get; }
            public Step FirstStep { get; }
        }
    }
}

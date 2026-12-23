namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>
    /// Stable codes of the reasons and score lines of the analysis. A code never changes from one version to the next: a
    /// caller can store it and translate it. New codes may be added.
    /// </summary>
    public static class ReasonCodes
    {
        /// <summary>Score line: automatic steps (create, update, assign, change status, stop, send e-mail without a template).</summary>
        public const string AutomaticStep = "automatic_step";

        /// <summary>Score line: branches of Check condition steps.</summary>
        public const string ConditionBranch = "condition_branch";

        /// <summary>Score line: nesting levels of conditions and waits beyond the first.</summary>
        public const string NestingLevel = "nesting_level";

        /// <summary>A related record is read or written. Value: the lookup column of the primary record.</summary>
        public const string RelatedRecord = "related_record";

        /// <summary>An e-mail is sent from a template. Value: the template id, when read.</summary>
        public const string EmailTemplate = "email_template";

        /// <summary>A wait for a duration or until a date.</summary>
        public const string WaitTimeout = "wait_timeout";

        /// <summary>A wait until a condition becomes true.</summary>
        public const string WaitCondition = "wait_condition";

        /// <summary>A child workflow is started. Value: the id of the child workflow, when read.</summary>
        public const string ChildWorkflow = "child_workflow";

        /// <summary>A custom workflow activity is run. Value: the full name of the activity class.</summary>
        public const string CustomActivity = "custom_activity";

        /// <summary>A "Perform action" step. Value: the name of the message (action or Custom API).</summary>
        public const string ActionCall = "action_call";

        /// <summary>An activity the parser does not recognise. Value: its element or class name.</summary>
        public const string UnknownActivity = "unknown_activity";

        /// <summary>The workflow is real-time (synchronous).</summary>
        public const string RealTime = "real_time";

        /// <summary>The XAML could not be read: the level is Redesign whatever the score. Value: the parser error.</summary>
        public const string UnreadableXaml = "unreadable_xaml";

        /// <summary>Target Deactivate: activated, automatic trigger, known history and no run over the period.</summary>
        public const string TargetNoRecentRuns = "target_no_recent_runs";

        /// <summary>Target Redesign: the complexity level is Redesign.</summary>
        public const string TargetRedesignLevel = "target_redesign_level";

        /// <summary>Target Plugin: the workflow is real-time.</summary>
        public const string TargetRealTime = "target_real_time";

        /// <summary>Target ChildFlow: the workflow only starts as a child workflow.</summary>
        public const string TargetChildWorkflowOnly = "target_child_workflow_only";

        /// <summary>Target InstantFlow: the workflow only starts on demand.</summary>
        public const string TargetOnDemandOnly = "target_on_demand_only";

        /// <summary>Target CloudFlow: the workflow starts on a record event (create, update or delete).</summary>
        public const string TargetAutomaticTrigger = "target_automatic_trigger";

        /// <summary>Target CloudFlow: the workflow has no trigger at all.</summary>
        public const string TargetNoTrigger = "target_no_trigger";
    }

    /// <summary>One reason of a verdict: a stable code, its value and the step it comes from, with an English message.</summary>
    public sealed class AnalysisReason
    {
        internal AnalysisReason(string code, string? value, string? stepId, string message)
        {
            Code = code;
            Value = value;
            StepId = stepId;
            Message = message;
        }

        /// <summary>Stable code (see <see cref="ReasonCodes"/>), to translate or to store.</summary>
        public string Code { get; }

        /// <summary>Value of the reason (activity class, child workflow id, lookup column…); null when the code has none.</summary>
        public string? Value { get; }

        /// <summary>Designer name of the step the reason comes from ("CustomActivityStep3"); null for the whole workflow.</summary>
        public string? StepId { get; }

        /// <summary>Readable explanation in English. Callers that translate use <see cref="Code"/> and <see cref="Value"/>.</summary>
        public string Message { get; }

        /// <inheritdoc />
        public override string ToString() => Code + (Value == null ? string.Empty : " (" + Value + ")") + (StepId == null ? string.Empty : " in " + StepId);
    }
}

using System;
using System.Globalization;

namespace Xrm.Workflow.Core.Analysis
{
    /// <summary>
    /// Identifies an analysis: package version, version of the rules and settings used. Two assessments with the same
    /// <see cref="Fingerprint"/> were made with the same rules and the same settings, so their verdicts can be compared.
    /// </summary>
    public sealed class AnalysisVersion : IEquatable<AnalysisVersion>
    {
        /// <summary>Version of the analysis rules, increased whenever a rule changes a verdict for the same inputs.</summary>
        public const int CurrentRulesVersion = 1;

        private readonly AnalysisSettings _settings;

        internal AnalysisVersion(AnalysisSettings settings)
        {
            PackageVersion = typeof(AnalysisVersion).Assembly.GetName().Version!.ToString();
            RulesVersion = CurrentRulesVersion;
            _settings = settings.Clone();
            Fingerprint = string.Format(
                CultureInfo.InvariantCulture,
                "rules={0};weights={1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12};levels={13},{14},{15};effort={16:R},{17:R},{18:R},{19:R};unused={20}",
                RulesVersion,
                settings.AutomaticStep, settings.ConditionBranch, settings.NestingLevel, settings.RelatedRecord, settings.EmailTemplate,
                settings.WaitTimeout, settings.WaitCondition, settings.ChildWorkflow, settings.CustomActivity, settings.ActionCall,
                settings.RealTime, settings.UnknownStep,
                settings.SimpleMax, settings.MediumMax, settings.ComplexMax,
                settings.SimpleDays, settings.MediumDays, settings.ComplexDays, settings.RedesignDays,
                settings.UnusedAfterDays);
        }

        /// <summary>Version of the HamzaBarrak.Xrm.Workflow.Core package that made the analysis ("1.2026.12.23.0").</summary>
        public string PackageVersion { get; }

        /// <summary>Version of the rules (<see cref="CurrentRulesVersion"/> at the time of the analysis).</summary>
        public int RulesVersion { get; }

        /// <summary>Copy of the settings used: weights, thresholds, effort and period.</summary>
        public AnalysisSettings Settings => _settings.Clone();

        /// <summary>
        /// Rules version and every setting, as invariant text
        /// ("rules=1;weights=1,2,3,2,3,3,8,4,10,4,5,5;levels=10,25,50;effort=0.25,0.5,1.5,3;unused=90").
        /// It does not include <see cref="PackageVersion"/>: a new package that keeps the rules keeps the fingerprint.
        /// </summary>
        public string Fingerprint { get; }

        /// <summary>True when both analyses used the same rules and settings (same <see cref="Fingerprint"/>).</summary>
        public bool Equals(AnalysisVersion? other) => other != null && Fingerprint == other.Fingerprint;

        /// <inheritdoc />
        public override bool Equals(object? obj) => Equals(obj as AnalysisVersion);

        /// <inheritdoc />
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Fingerprint);

        /// <inheritdoc />
        public override string ToString() => PackageVersion + " (" + Fingerprint + ")";
    }
}

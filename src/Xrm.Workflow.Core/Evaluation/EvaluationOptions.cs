using System;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Evaluation
{
    /// <summary>Options of <see cref="ValueEvaluator"/>.</summary>
    public sealed class EvaluationOptions
    {
        /// <summary>Value of "Process > Execution Time" (<see cref="CurrentTimeValue"/>). Default: DateTime.UtcNow at the call.</summary>
        public DateTime? Now { get; set; }

        /// <summary>Formatting of numbers and dates joined into a text (<see cref="TextTemplate"/>). Default: invariant culture.</summary>
        public IFormatProvider? FormatProvider { get; set; }
    }
}

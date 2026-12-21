using System;
using System.Collections.Generic;
using Xrm.Workflow.Core.Evaluation;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Tests.Evaluation
{
    /// <summary>Column values keyed by record and column, with the calls received.</summary>
    internal sealed class FakeRecordValueSource : IRecordValueSource
    {
        private readonly Dictionary<(RecordReference Record, string Attribute), EvaluatedValue?> _values =
            new Dictionary<(RecordReference, string), EvaluatedValue?>();
        private readonly Func<RecordReference, string, EvaluatedValue?>? _fallback;

        public FakeRecordValueSource(Func<RecordReference, string, EvaluatedValue?>? fallback = null)
        {
            _fallback = fallback;
        }

        /// <summary>A source that cannot read any column.</summary>
        public static FakeRecordValueSource Unavailable() => new FakeRecordValueSource((record, attribute) => null);

        public List<(RecordReference Record, string Attribute)> Calls { get; } = new List<(RecordReference, string)>();

        public FakeRecordValueSource Primary(string attribute, EvaluatedValue? value) => Set(RecordReference.Primary("account"), attribute, value);

        public FakeRecordValueSource Set(RecordReference record, string attribute, EvaluatedValue? value)
        {
            _values[(record, attribute)] = value;
            return this;
        }

        public EvaluatedValue? GetValue(RecordReference record, string attribute)
        {
            Calls.Add((record, attribute));
            if (_values.TryGetValue((record, attribute), out var value)) return value;
            return _fallback?.Invoke(record, attribute);
        }
    }
}

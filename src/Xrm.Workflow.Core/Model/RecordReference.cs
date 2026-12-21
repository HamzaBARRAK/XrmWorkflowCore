using System;

namespace Xrm.Workflow.Core.Model
{
    /// <summary>Which record a step or a dynamic value refers to.</summary>
    public enum RecordKind
    {
        /// <summary>The record that started the workflow.</summary>
        Primary,

        /// <summary>A record reached through a lookup of the primary record ("related_parentaccountid#account").</summary>
        Related,

        /// <summary>A record created by an earlier step of the workflow.</summary>
        CreatedByStep,

        /// <summary>The reference could not be read.</summary>
        Unknown,
    }

    /// <summary>
    /// A record as named in the workflow XAML: <c>InputEntities("primaryEntity")</c>,
    /// <c>InputEntities("related_parentaccountid#account")</c> or <c>CreatedEntities("CreateStep1_localParameter")</c>.
    /// </summary>
    public sealed class RecordReference : IEquatable<RecordReference>
    {
        private RecordReference(RecordKind kind, string? entity, string? lookupAttribute, string? stepId, string raw)
        {
            Kind = kind;
            Entity = entity;
            LookupAttribute = lookupAttribute;
            StepId = stepId;
            Raw = raw;
        }

        /// <summary>Whether the record is the primary record, a related record, a record created by a step, or unknown.</summary>
        public RecordKind Kind { get; }

        /// <summary>Logical name of the table, when known.</summary>
        public string? Entity { get; }

        /// <summary>Lookup column of the primary record, for <see cref="RecordKind.Related"/>.</summary>
        public string? LookupAttribute { get; }

        /// <summary>Step that created the record, for <see cref="RecordKind.CreatedByStep"/>.</summary>
        public string? StepId { get; }

        /// <summary>The key as written in the XAML.</summary>
        public string Raw { get; }

        /// <summary>The record that started the workflow, of table <paramref name="entity"/>.</summary>
        public static RecordReference Primary(string? entity) => new RecordReference(RecordKind.Primary, entity, null, null, "primaryEntity");

        /// <summary>The record of table <paramref name="entity"/> reached through the lookup column <paramref name="lookupAttribute"/> of the primary record.</summary>
        public static RecordReference Related(string lookupAttribute, string? entity) =>
            new RecordReference(RecordKind.Related, entity, lookupAttribute, null, "related_" + lookupAttribute + "#" + entity);

        /// <summary>The record of table <paramref name="entity"/> created by the step <paramref name="stepId"/> ("CreateStep1").</summary>
        public static RecordReference CreatedBy(string stepId, string? entity) =>
            new RecordReference(RecordKind.CreatedByStep, entity, null, stepId, stepId + "_localParameter");

        /// <summary>A reference that could not be read, kept as the raw key <paramref name="raw"/>.</summary>
        public static RecordReference Unknown(string raw, string? entity) => new RecordReference(RecordKind.Unknown, entity, null, null, raw);

        /// <summary>Reads an entity key such as <c>primaryEntity#Temp</c> or <c>related_parentaccountid#account#Temp</c>.</summary>
        public static RecordReference FromKey(string key, string? entity, string? primaryEntity)
        {
            var parts = key.Split('#');
            var head = parts[0];
            if (string.Equals(head, "primaryEntity", StringComparison.OrdinalIgnoreCase))
                return Primary(entity ?? primaryEntity);
            if (head.StartsWith("related_", StringComparison.OrdinalIgnoreCase))
            {
                var relatedEntity = parts.Length > 1 && !string.Equals(parts[1], "Temp", StringComparison.OrdinalIgnoreCase) ? parts[1] : entity;
                return Related(head.Substring("related_".Length).ToLowerInvariant(), relatedEntity?.ToLowerInvariant());
            }
            const string local = "_localParameter";
            if (head.EndsWith(local, StringComparison.OrdinalIgnoreCase))
                return CreatedBy(head.Substring(0, head.Length - local.Length), entity);
            return Unknown(key, entity);
        }

        /// <summary>
        /// True when both references designate the same record: same kind and, ignoring case, same table, lookup column
        /// and step. Unknown references must also have the same raw key.
        /// </summary>
        public bool Equals(RecordReference? other) =>
            other != null
            && Kind == other.Kind
            && string.Equals(Entity, other.Entity, StringComparison.OrdinalIgnoreCase)
            && string.Equals(LookupAttribute, other.LookupAttribute, StringComparison.OrdinalIgnoreCase)
            && string.Equals(StepId, other.StepId, StringComparison.OrdinalIgnoreCase)
            && (Kind != RecordKind.Unknown || Raw == other.Raw);

        /// <inheritdoc />
        public override bool Equals(object? obj) => Equals(obj as RecordReference);

        /// <inheritdoc />
        public override int GetHashCode() =>
            ((int)Kind * 397) ^ (LookupAttribute?.ToLowerInvariant().GetHashCode() ?? 0) ^ (StepId?.ToLowerInvariant().GetHashCode() ?? 0);

        /// <inheritdoc />
        public override string ToString()
        {
            switch (Kind)
            {
                case RecordKind.Primary: return Entity ?? "primary record";
                case RecordKind.Related: return LookupAttribute + " (" + Entity + ")";
                case RecordKind.CreatedByStep: return "record created by " + StepId;
                default: return Raw;
            }
        }
    }
}

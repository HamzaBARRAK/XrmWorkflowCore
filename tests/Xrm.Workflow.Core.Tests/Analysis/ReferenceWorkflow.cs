using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Xrm.Workflow.Core.Analysis;
using Xrm.Workflow.Core.Model;

namespace Xrm.Workflow.Core.Tests.Analysis
{
    /// <summary>A reference workflow of corpus/reference: its XAML and the columns of its <c>workflow</c> record.</summary>
    [DataContract]
    internal sealed class ReferenceWorkflow
    {
        [DataMember(Name = "id")] public string Id { get; set; } = string.Empty;
        [DataMember(Name = "name")] public string Name { get; set; } = string.Empty;
        [DataMember(Name = "primaryEntity")] public string PrimaryEntity { get; set; } = string.Empty;
        [DataMember(Name = "mode")] public string Mode { get; set; } = string.Empty;
        [DataMember(Name = "scope")] public string Scope { get; set; } = string.Empty;
        [DataMember(Name = "runAs")] public string RunAs { get; set; } = string.Empty;
        [DataMember(Name = "triggerOnCreate")] public bool TriggerOnCreate { get; set; }
        [DataMember(Name = "triggerOnDelete")] public bool TriggerOnDelete { get; set; }
        [DataMember(Name = "triggerOnUpdateAttributeList")] public string? TriggerOnUpdateAttributeList { get; set; }
        [DataMember(Name = "onDemand")] public bool OnDemand { get; set; }
        [DataMember(Name = "subprocess")] public bool Subprocess { get; set; }
        [DataMember(Name = "createStage")] public int CreateStage { get; set; }
        [DataMember(Name = "updateStage")] public int UpdateStage { get; set; }
        [DataMember(Name = "deleteStage")] public int DeleteStage { get; set; }
        [DataMember(Name = "isActivated")] public bool IsActivated { get; set; }
        [DataMember(Name = "deletesCompletedJobs")] public bool DeletesCompletedJobs { get; set; }
        [DataMember(Name = "runs90Days")] public int? Runs90Days { get; set; }
        [DataMember(Name = "historyTruncated")] public bool? HistoryTruncated { get; set; }

        public string Xaml { get; private set; } = string.Empty;

        public static ReferenceWorkflow Read(string fileName)
        {
            var json = Corpus.Read(Path.Combine("reference", fileName + ".json"));
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var workflow = (ReferenceWorkflow)new DataContractJsonSerializer(typeof(ReferenceWorkflow)).ReadObject(stream)!;
            workflow.Xaml = Corpus.Read(Path.Combine("reference", fileName + ".xaml"));
            return workflow;
        }

        public WorkflowModel Model() => WorkflowModel.FromXaml(
            Guid.Parse(Id),
            Name,
            PrimaryEntity,
            (WorkflowMode)Enum.Parse(typeof(WorkflowMode), Mode),
            (WorkflowScope)Enum.Parse(typeof(WorkflowScope), Scope),
            (WorkflowRunAs)Enum.Parse(typeof(WorkflowRunAs), RunAs),
            WorkflowTrigger.FromColumns(TriggerOnCreate, TriggerOnDelete, TriggerOnUpdateAttributeList, OnDemand, Subprocess, CreateStage, UpdateStage, DeleteStage),
            Xaml);

        /// <summary>The run history as Dataverse Workflow Migrator reads it: purged, truncated, or complete; unknown without a count.</summary>
        public WorkflowUsage Usage() =>
            Runs90Days == null ? WorkflowUsage.Unknown
            : DeletesCompletedJobs ? WorkflowUsage.Purged(IsActivated, Runs90Days.Value)
            : HistoryTruncated == true ? WorkflowUsage.Truncated(IsActivated, Runs90Days.Value)
            : WorkflowUsage.Known(IsActivated, Runs90Days.Value);
    }
}

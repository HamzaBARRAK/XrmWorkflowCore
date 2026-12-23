using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xrm.Workflow.Core.Analysis;
using Xrm.Workflow.Core.Evaluation;
using Xrm.Workflow.Core.Model;
using Xrm.Workflow.Core.Parsing;
using Xrm.Workflow.Core.Tests.Analysis;
using Xrm.Workflow.Core.Tests.Evaluation;
using Xunit;

namespace Xrm.Workflow.Core.Tests.Parsing
{
    /// <summary>
    /// Business rules, calculated column definitions, waits with several branches and the columns read by a definition
    /// (corpus/synthetic syn-08 to syn-13), and the classic workflows that must read as before.
    /// </summary>
    public class BusinessRuleParserTests
    {
        [Fact]
        public void Set_field_value_and_set_default_value_are_steps_of_their_branch()
        {
            var condition = Condition("syn-08-br-set-value-and-default.xaml");

            Assert.Equal("creditlimit GreaterThan 50000", condition.Branches[0].Condition!.ToString());
            var set = Assert.IsType<SetFieldValueStep>(Assert.Single(condition.Branches[0].Steps));
            Assert.False(set.IsDefaultValue);
            Assert.Equal("Set field value", set.Kind);
            Assert.Equal(RecordKind.Primary, set.Record.Kind);
            Assert.Equal("account", set.Record.Entity);
            var column = Assert.Single(set.Assignments);
            Assert.Equal("creditonhold", column.Attribute);
            Assert.IsType<UnknownValue>(column.Value);

            Assert.Null(condition.Branches[1].Condition);
            var @default = Assert.IsType<SetFieldValueStep>(Assert.Single(condition.Branches[1].Steps));
            Assert.True(@default.IsDefaultValue);
            Assert.Equal("Set default value", @default.Kind);
            Assert.Equal("paymenttermscode", Assert.Single(@default.Assignments).Attribute);
        }

        [Fact]
        public void Set_field_value_without_attribute_takes_the_columns_set_just_before_it_with_their_value()
        {
            var condition = Condition("syn-09-br-set-entity-property-then-set-value.xaml");

            Assert.Equal("industrycode Equal 7", condition.Branches[0].Condition!.ToString());
            var set = Assert.IsType<SetFieldValueStep>(Assert.Single(condition.Branches[0].Steps));
            var column = Assert.Single(set.Assignments);
            Assert.Equal("customertypecode", column.Attribute);
            var value = Assert.IsType<LiteralValue>(column.Value);
            Assert.Equal(LiteralType.OptionSet, value.Type);
            Assert.Equal("3", value.Text);

            // The Else branch sets a column and saves it with no step: an implicit update, in that branch.
            Assert.Null(condition.Branches[1].Condition);
            var implicitUpdate = Assert.IsType<ImplicitUpdateStep>(Assert.Single(condition.Branches[1].Steps));
            Assert.Equal("accountcategorycode", Assert.Single(implicitUpdate.Assignments).Attribute);
        }

        [Fact]
        public void Columns_set_without_update_are_an_implicit_step_at_the_end_of_their_branch()
        {
            var condition = Condition("syn-10-br-set-entity-property-without-update.xaml");

            Assert.Equal(2, condition.Branches.Count);
            Assert.Equal("name NotNull", condition.Branches[0].Condition!.ToString());
            var then = Assert.IsType<ImplicitUpdateStep>(Assert.Single(condition.Branches[0].Steps));
            Assert.Equal(new[] { "description", "websiteurl" }, then.Assignments.Select(a => a.Attribute));
            Assert.Equal(RecordKind.Primary, then.Record.Kind);
            Assert.Equal("account", then.Record.Entity);
            Assert.Equal("Columns set (no update)", then.Kind);

            Assert.Null(condition.Branches[1].Condition);
            var otherwise = Assert.IsType<ImplicitUpdateStep>(Assert.Single(condition.Branches[1].Steps));
            Assert.Equal("fax", Assert.Single(otherwise.Assignments).Attribute);
        }

        [Fact]
        public void Attribute_name_argument_and_a_column_of_another_table()
        {
            var condition = Condition("syn-11-br-attribute-name-and-other-table.xaml");

            Assert.Equal("telephone1 Like \"+33\"", condition.Branches[0].Condition!.ToString());
            var steps = condition.Branches[0].Steps.Cast<SetFieldValueStep>().ToList();
            Assert.Equal(2, steps.Count);
            Assert.Equal("address1_country", Assert.Single(steps[0].Assignments).Attribute);
            Assert.Equal("account", steps[0].Record.Entity);
            // The table of the activity is kept, so that callers can leave out the columns of another table.
            Assert.Equal("jobtitle", Assert.Single(steps[1].Assignments).Attribute);
            Assert.Equal("contact", steps[1].Record.Entity);

            // No Entity argument: the primary record of the table named by the activity.
            var @default = Assert.IsType<SetFieldValueStep>(Assert.Single(condition.Branches[1].Steps));
            Assert.True(@default.IsDefaultValue);
            Assert.Equal("address1_city", Assert.Single(@default.Assignments).Attribute);
            Assert.Equal(RecordKind.Primary, @default.Record.Kind);
            Assert.Equal("account", @default.Record.Entity);
        }

        [Fact]
        public void Calculated_column_definition_gives_the_columns_read_and_the_column_computed()
        {
            var result = Corpus.ParseSynthetic("syn-12-calculated-column.xaml");

            Assert.Null(result.Error);
            var computed = Assert.IsType<ImplicitUpdateStep>(Assert.Single(result.Steps));
            var column = Assert.Single(computed.Assignments);
            Assert.Equal("new_revenueperemployee", column.Attribute);
            Assert.Equal("revenue", Assert.IsType<FieldValue>(column.Value).Attribute);

            Assert.Equal(new[] { "revenue", "numberofemployees" },
                result.FieldsRead.Where(f => f.Record.Kind == RecordKind.Primary).Select(f => f.Attribute));
            var parent = Assert.Single(result.FieldsRead, f => f.Record.Kind == RecordKind.Related);
            Assert.Equal("name", parent.Attribute);
            Assert.Equal("parentaccountid", parent.Record.LookupAttribute);
        }

        [Fact]
        public void Columns_read_include_the_ones_no_step_uses()
        {
            const string xaml = "<Activity xmlns=\"http://schemas.microsoft.com/netfx/2009/xaml/activities\""
                + " xmlns:mxswa=\"clr-namespace:Microsoft.Xrm.Sdk.Workflow.Activities;assembly=Microsoft.Xrm.Sdk.Workflow\""
                + " xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"><mxswa:Workflow>"
                + "<mxswa:GetEntityProperty Attribute=\"revenue\" Entity=\"[InputEntities(&quot;primaryEntity&quot;)]\" EntityName=\"account\" Value=\"[r1]\" />"
                + "<mxswa:GetEntityProperty Attribute=\"name\" Entity=\"[InputEntities(&quot;primaryEntity&quot;)]\" EntityName=\"account\" Value=\"[n1]\" />"
                + "<mxswa:GetEntityProperty Attribute=\"name\" Entity=\"[InputEntities(&quot;primaryEntity&quot;)]\" EntityName=\"account\" Value=\"[n2]\" />"
                + "<Sequence DisplayName=\"UpdateStep1\">"
                + "<mxswa:SetEntityProperty Attribute=\"description\" Entity=\"[UpdatedEntities(&quot;primaryEntity#Temp&quot;)]\" EntityName=\"account\" Value=\"[n1]\" />"
                + "<mxswa:UpdateEntity DisplayName=\"UpdateStep1\" Entity=\"[UpdatedEntities(&quot;primaryEntity#Temp&quot;)]\" EntityName=\"account\" />"
                + "</Sequence></mxswa:Workflow></Activity>";

            var result = WorkflowXamlParser.Parse(xaml, "account");

            var update = Assert.IsType<UpdateStep>(Assert.Single(result.Steps));
            Assert.Equal(new[] { "name" }, update.Fields.Select(f => f.Attribute));
            Assert.Equal(new[] { "revenue", "name" }, result.FieldsRead.Select(f => f.Attribute));
        }

        [Fact]
        public void Every_branch_of_a_wait_is_kept()
        {
            var result = Corpus.ParseSynthetic("syn-13-wait-several-branches.xaml");

            var wait = Assert.IsType<WaitStep>(Assert.Single(result.Steps));
            Assert.Equal("statuscode In 1, 2", wait.Condition!.ToString());
            var related = Assert.IsType<UpdateStep>(Assert.Single(wait.Steps));
            Assert.Equal(RecordKind.Related, related.Record.Kind);

            var other = Assert.Single(wait.OtherBranches);
            Assert.Null(other.Condition);
            var self = Assert.IsType<UpdateStep>(Assert.Single(other.Steps));
            Assert.Equal(RecordKind.Primary, self.Record.Kind);
            Assert.Equal("name", Assert.Single(self.Assignments).Attribute);
            Assert.Equal(new Step[] { related, self }, wait.Children);
        }

        [Fact]
        public void A_wait_until_a_date_column_reads_its_own_timeout_not_the_one_of_a_nested_wait()
        {
            // WMREF-11: "wait until created on + 2 minutes", then a nested "wait a day" whose timeout comes first in the XAML.
            var waits = ReferenceWorkflow.Read("wmref-11-account-create-timed-waits").Model().AllSteps.OfType<WaitStep>().ToList();
            var createdOn = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc);
            var now = new DateTime(2026, 12, 21, 9, 30, 0, DateTimeKind.Utc);
            var source = new FakeRecordValueSource().Primary("createdon", EvaluatedValue.FromDateTime(createdOn));
            var options = new EvaluationOptions { Now = now };

            var first = waits.Single(w => w.Id == "WaitStep1");
            Assert.True(first.IsTimeout);
            Assert.Equal(new[] { "createdon" }, first.Fields.Select(f => f.Attribute));
            Assert.Equal(createdOn.AddMinutes(2), ValueEvaluator.Evaluate(first.Until, source, options).Value!.Value);

            var nested = waits.Single(w => w.Id == "WaitStep4");
            Assert.Empty(nested.Fields);
            Assert.Equal(now.AddDays(1), ValueEvaluator.Evaluate(nested.Until, source, options).Value!.Value);
        }

        [Fact]
        public void Classic_workflows_of_the_corpus_have_no_business_rule_step_and_no_wait_with_several_branches()
        {
            var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "corpus", "reference"), "*.xaml")
                .Concat(Enumerable.Range(1, 7).SelectMany(n => Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "corpus", "synthetic"), "syn-0" + n + "-*.xaml")))
                .ToList();
            Assert.Equal(21, files.Count);

            foreach (var file in files)
            {
                var steps = Flatten(WorkflowXamlParser.Parse(File.ReadAllText(file), "account").Steps).ToList();
                Assert.DoesNotContain(steps, s => s is SetFieldValueStep || s is ImplicitUpdateStep);
                Assert.All(steps.OfType<WaitStep>(), w => Assert.Empty(w.OtherBranches));
            }
        }

        [Fact]
        public void Business_rule_steps_are_not_scored()
        {
            var steps = Corpus.ParseSynthetic("syn-10-br-set-entity-property-without-update.xaml").Steps;
            var model = new WorkflowModel(Guid.Empty, "Business rule", "account", WorkflowMode.Background, WorkflowScope.Organization,
                WorkflowRunAs.Owner, new WorkflowTrigger(false, false, false), steps);

            var result = new ComplexityAnalyzer().Analyze(model);

            Assert.Equal("Condition branches x 2 = 4", string.Join("|", result.Items));
        }

        [Fact]
        public void Constructors_of_the_previous_version_give_empty_new_members()
        {
            var wait = new WaitStep("WaitStep1", null, null, new CurrentTimeValue(), Array.Empty<Step>());
            Assert.Empty(wait.OtherBranches);
            Assert.Empty(new XamlParseResult(Array.Empty<Step>(), null).FieldsRead);
        }

        private static ConditionStep Condition(string file)
        {
            var result = Corpus.ParseSynthetic(file);
            Assert.Null(result.Error);
            return Assert.IsType<ConditionStep>(Assert.Single(result.Steps));
        }

        private static IEnumerable<Step> Flatten(IEnumerable<Step> steps) =>
            steps.SelectMany(s => new[] { s }.Concat(Flatten(s.Children)));
    }
}

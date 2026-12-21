using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xrm.Workflow.Core.Evaluation;
using Xrm.Workflow.Core.Model;
using Xrm.Workflow.Core.Parsing;
using Xunit;

namespace Xrm.Workflow.Core.Tests.Evaluation
{
    /// <summary>The evaluator on the values read from the synthetic corpus (corpus/synthetic).</summary>
    public class ValueEvaluatorCorpusTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 21, 9, 30, 0, DateTimeKind.Utc);
        private static readonly EvaluationOptions Options = new EvaluationOptions { Now = Now };
        private static readonly Guid ContactId = new Guid("12345678-1234-4234-8234-123456789012");

        [Fact]
        public void Custom_activity_inputs_are_read_from_the_primary_record()
        {
            var activity = CustomActivity("syn-03-waits-custom-v5.xaml", "CustomActivityStep3");
            var source = new FakeRecordValueSource()
                .Primary("revenue", EvaluatedValue.FromMoney(1250000.50m))
                .Primary("numberofemployees", EvaluatedValue.FromInteger(42));

            var revenue = ValueEvaluator.EvaluateInput(activity, "Revenue", source, Options);
            var employees = ValueEvaluator.EvaluateInput(activity, "Employees", source, Options);
            var account = ValueEvaluator.EvaluateInput(activity, "Account", source, Options);

            Assert.Equal(ValueKind.Money, revenue.Value!.Kind);
            Assert.Equal(1250000.50m, revenue.Value.Value);
            Assert.Equal(ValueKind.Integer, employees.Value!.Kind);
            Assert.Equal(42, employees.Value.Value);
            Assert.Equal(EvaluationStatus.NotSet, account.Status);
            Assert.Null(account.Value);
        }

        [Fact]
        public void Custom_activity_inputs_report_an_unreadable_column()
        {
            var activity = CustomActivity("syn-03-waits-custom-v5.xaml", "CustomActivityStep3");
            var source = FakeRecordValueSource.Unavailable();

            foreach (var input in new[] { "Revenue", "Employees" })
            {
                var result = ValueEvaluator.EvaluateInput(activity, input, source, Options);

                Assert.Equal(EvaluationStatus.InputRequired, result.Status);
                Assert.Equal(EvaluationReason.ValueUnavailable, result.Reason);
            }
            Assert.Contains("revenue", ValueEvaluator.EvaluateInput(activity, "Revenue", source, Options).Message);
            Assert.Equal(EvaluationStatus.NotSet, ValueEvaluator.EvaluateInput(activity, "Account", source, Options).Status);
        }

        [Fact]
        public void Add_days_operator_is_not_confirmed_and_is_reported()
        {
            // The classic designer writes "N days after" as Add with an XrmTimeSpan duration (confirmed on a trial
            // environment); AddDays only exists in the synthetic corpus, so it is reported instead of guessed.
            var wait = Steps("syn-03-waits-custom-v5.xaml").OfType<WaitStep>().First(w => w.Id == "WaitStep1");
            var source = new FakeRecordValueSource().Primary("createdon", EvaluatedValue.FromDateTime(Now));

            var result = ValueEvaluator.Evaluate(wait.Until, source, Options);

            Assert.Equal(EvaluationReason.UnsupportedOperator, result.Reason);
            Assert.Contains("AddDays", result.Message);
        }

        [Fact]
        public void Inputs_of_a_custom_activity_in_the_5_0_shape_are_evaluated_or_reported()
        {
            var activity = Steps("syn-03-waits-custom-v5.xaml").OfType<CustomActivityStep>().Single(s => s.TypeName == "Legacy.Tools.ArchiveRecord");

            foreach (var input in activity.Inputs)
            {
                var result = ValueEvaluator.EvaluateInput(activity, input.Key, Everything(), Options);
                Assert.True(result.IsComplete || result.Message != null, input.Key + ": " + result);
            }
            Assert.Equal(EvaluationReason.UnknownExpression, ValueEvaluator.EvaluateInput(activity, "Target", Everything(), Options).Reason);
        }

        [Fact]
        public void Output_of_an_earlier_custom_activity_requires_input()
        {
            var update = Steps("syn-03-waits-custom-v5.xaml").OfType<UpdateStep>().Single(s => s.Id == "UpdateStep4");

            var result = ValueEvaluator.Evaluate(update.Assignments.Single().Value, Everything(), Options);

            Assert.Equal(EvaluationReason.StepOutput, result.Reason);
            Assert.Contains("CustomActivityStep3", result.Message);
            Assert.Contains("Summary", result.Message);
        }

        [Fact]
        public void Update_and_create_values_of_syn_01_are_computed()
        {
            var steps = Steps("syn-01-update-create.xaml");
            var update = steps.OfType<UpdateStep>().First();
            var create = steps.OfType<CreateStep>().First();
            var accountId = Guid.NewGuid();
            var source = new FakeRecordValueSource()
                .Primary("name", EvaluatedValue.FromString("Contoso"))
                .Primary("accountid", EvaluatedValue.FromEntityReference("account", accountId, "Contoso"));

            Assert.Equal("Reviewed: Contoso", Value(update, "description", source).Value);
            var onHold = Value(update, "creditonhold", source);
            Assert.Equal(ValueKind.Boolean, onHold.Kind);
            Assert.Equal(true, onHold.Value);
            var industry = Value(update, "industrycode", source);
            Assert.Equal(ValueKind.OptionSet, industry.Kind);
            Assert.Equal(7, industry.Value);
            var regarding = Value(create, "regardingobjectid", source);
            Assert.Equal(ValueKind.EntityReference, regarding.Kind);
            Assert.Equal(new RecordId("account", accountId), regarding.Value);

            // "Add days" on the execution time is written AddDays in this synthetic file: not confirmed, reported.
            var due = ValueEvaluator.Evaluate(create.Assignments.Single(a => a.Attribute == "scheduledend").Value, source, Options);
            Assert.Equal(EvaluationReason.UnsupportedOperator, due.Reason);
        }

        [Fact]
        public void Text_default_value_and_action_output_of_syn_05()
        {
            var steps = Steps("syn-05-action-text-add.xaml");
            var create = steps.OfType<CreateStep>().First();
            var accountId = Guid.NewGuid();
            var source = new FakeRecordValueSource()
                .Primary("name", EvaluatedValue.FromString("Fabrikam"))
                .Primary("accountid", EvaluatedValue.FromEntityReference("account", accountId, "Fabrikam"));

            Assert.Equal("Account: Fabrikam", Value(create, "subject", source).Value);
            Assert.Equal(new RecordId("account", accountId), Value(create, "regardingobjectid", source).Value);

            // The "Perform action" output reused by the condition that follows it.
            var condition = steps.OfType<ConditionStep>().Single();
            var comparison = Assert.IsType<ComparisonCondition>(condition.Branches[0].Condition);
            var output = ValueEvaluator.Evaluate(comparison.Operand, source, Options);
            Assert.Equal(EvaluationReason.StepOutput, output.Reason);
            Assert.Contains("InvokeSdkMessageStep2", output.Message);
            Assert.Contains("Approved", output.Message);
        }

        [Fact]
        public void Date_column_plus_a_duration_and_email_parties_of_syn_06()
        {
            var steps = Steps("syn-06-waits-email-child.xaml");
            var createdOn = new DateTime(2026, 1, 31, 22, 0, 0, DateTimeKind.Utc);
            var source = new FakeRecordValueSource()
                .Primary("createdon", EvaluatedValue.FromDateTime(createdOn))
                .Primary("primarycontactid", EvaluatedValue.FromEntityReference("contact", ContactId, "Nancy Davolio"));

            var waits = steps.OfType<WaitStep>().ToList();
            Assert.Equal(Now.AddDays(1), ValueEvaluator.Evaluate(waits.Single(w => w.Id == "WaitStep1").Until, source, Options).Value!.Value);
            Assert.Equal(createdOn.AddHours(2).AddMinutes(30), ValueEvaluator.Evaluate(waits.Single(w => w.Id == "WaitStep4").Until, source, Options).Value!.Value);

            var email = steps.OfType<SendEmailStep>().Single();
            var from = Value(email, "from", source);
            var to = Value(email, "to", source);
            Assert.Equal(new RecordId("systemuser", new Guid("bbbbbbbb-cccc-4ddd-8eee-ffffffffffff")), from.Value);
            Assert.Equal(new RecordId("contact", ContactId), to.Value);

            // The two parties of the e-mail as one party list.
            var parties = new PartyListValue(email.Assignments.Where(a => a.Attribute == "from" || a.Attribute == "to").Select(a => a.Value));
            var list = ValueEvaluator.Evaluate(parties, source, Options);
            Assert.Equal(ValueKind.PartyList, list.Value!.Kind);
            Assert.Equal(new[] { (RecordId)from.Value!, (RecordId)to.Value! }, (IReadOnlyList<RecordId>)list.Value.Value!);
        }

        [Fact]
        public void Fixed_user_of_the_assign_step_is_a_systemuser_reference()
        {
            var assign = Steps("syn-07-assign-template.xaml").OfType<AssignStep>().Single();

            var owner = ValueEvaluator.Evaluate(assign.Owner, Everything(), Options);

            Assert.Equal(ValueKind.EntityReference, owner.Value!.Kind);
            Assert.Equal(new RecordId("systemuser", new Guid("dddddddd-1111-4222-8333-444444444444")), owner.Value.Value);
        }

        public static TheoryData<string> CorpusFiles()
        {
            var data = new TheoryData<string>();
            foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "corpus", "synthetic"), "*.xaml").OrderBy(f => f, StringComparer.Ordinal))
                data.Add(Path.GetFileName(file));
            return data;
        }

        [Theory]
        [MemberData(nameof(CorpusFiles))]
        public void Every_value_of_the_corpus_evaluates_without_exception(string file)
        {
            var values = AllValues(Corpus.ParseSynthetic(file).Steps).ToList();

            foreach (var source in new[] { Everything(), FakeRecordValueSource.Unavailable(), new FakeRecordValueSource((r, a) => EvaluatedValue.Null) })
            {
                foreach (var value in values)
                {
                    var result = ValueEvaluator.Evaluate(value, source, Options);
                    Assert.True(result.IsComplete ? result.Value != null && result.Message == null : result.Message != null, value + ": " + result);
                }
            }
        }

        /// <summary>A source that returns a value for every column: a text, or a date for the date columns used by the corpus.</summary>
        private static FakeRecordValueSource Everything() =>
            new FakeRecordValueSource((record, attribute) =>
                attribute.EndsWith("on", StringComparison.Ordinal) ? EvaluatedValue.FromDateTime(Now)
                : attribute.EndsWith("id", StringComparison.Ordinal) ? EvaluatedValue.FromEntityReference(record.Entity ?? "account", ContactId, attribute)
                : EvaluatedValue.FromString(attribute));

        private static IEnumerable<ValueExpression> AllValues(IEnumerable<Step> steps)
        {
            foreach (var step in steps)
            {
                switch (step)
                {
                    case CreateStep create: foreach (var a in create.Assignments) yield return a.Value; break;
                    case UpdateStep update: foreach (var a in update.Assignments) yield return a.Value; break;
                    case SendEmailStep email: foreach (var a in email.Assignments) yield return a.Value; break;
                    case AssignStep assign: yield return assign.Owner; break;
                    case CustomActivityStep custom: foreach (var i in custom.Inputs) yield return i.Value; break;
                    case ActionStep action: foreach (var i in action.Inputs) yield return i.Value; break;
                    case StopStep stop when stop.Message != null: yield return stop.Message; break;
                    case WaitStep wait when wait.Until != null: yield return wait.Until; break;
                    case ConditionStep condition:
                        foreach (var comparison in condition.Branches.Select(b => b.Condition).OfType<ComparisonCondition>())
                        {
                            yield return comparison.Operand;
                            foreach (var v in comparison.Values) yield return v;
                        }
                        break;
                }
                foreach (var value in AllValues(step.Children)) yield return value;
            }
        }

        private static IReadOnlyList<Step> Steps(string file)
        {
            var result = Corpus.ParseSynthetic(file);
            Assert.Null(result.Error);
            var all = new List<Step>();
            void Walk(IEnumerable<Step> steps)
            {
                foreach (var step in steps)
                {
                    all.Add(step);
                    Walk(step.Children);
                }
            }
            Walk(result.Steps);
            return all;
        }

        private static CustomActivityStep CustomActivity(string file, string id) => Steps(file).OfType<CustomActivityStep>().Single(s => s.Id == id);

        private static EvaluatedValue Value(Step step, string attribute, IRecordValueSource source)
        {
            var assignments = step is CreateStep c ? c.Assignments : step is UpdateStep u ? u.Assignments : ((SendEmailStep)step).Assignments;
            var result = ValueEvaluator.Evaluate(assignments.Single(a => a.Attribute == attribute).Value, source, Options);
            Assert.True(result.IsComplete, attribute + ": " + result);
            return result.Value!;
        }
    }
}

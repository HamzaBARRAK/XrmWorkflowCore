using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Xrm.Workflow.Core.Evaluation;
using Xrm.Workflow.Core.Model;
using Xunit;

namespace Xrm.Workflow.Core.Tests.Evaluation
{
    /// <summary>The evaluator on values built by hand.</summary>
    public class ValueEvaluatorTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 21, 9, 30, 0, DateTimeKind.Utc);
        private static readonly EvaluationOptions Options = new EvaluationOptions { Now = Now };
        private static readonly RecordReference Primary = RecordReference.Primary("account");
        private static readonly Guid UserId = new Guid("dddddddd-1111-4222-8333-444444444444");

        [Theory]
        [InlineData(LiteralType.String, "Hello", null, ValueKind.String, "Hello")]
        [InlineData(LiteralType.Integer, "-42", null, ValueKind.Integer, -42)]
        [InlineData(LiteralType.Boolean, "true", null, ValueKind.Boolean, true)]
        [InlineData(LiteralType.OptionSet, "100000001", null, ValueKind.OptionSet, 100000001)]
        [InlineData(LiteralType.Double, "1.5E3", null, ValueKind.Double, 1500d)]
        public void Literal_is_typed(LiteralType type, string text, string? entity, ValueKind kind, object expected)
        {
            var result = Evaluate(new LiteralValue(type, text, entity));

            Assert.Equal(kind, result.Value!.Kind);
            Assert.Equal(expected, result.Value.Value);
        }

        [Fact]
        public void Decimal_money_date_reference_and_null_literals_are_typed()
        {
            Assert.Equal(12.75m, Complete(new LiteralValue(LiteralType.Decimal, "12.75")).Value);
            var money = Complete(new LiteralValue(LiteralType.Money, "1000.5"));
            Assert.Equal(ValueKind.Money, money.Kind);
            Assert.Equal(1000.5m, money.Value);

            var date = Complete(new LiteralValue(LiteralType.DateTime, "2026, 1, 31, 10, 15, 0"));
            Assert.Equal(new DateTime(2026, 1, 31, 10, 15, 0, DateTimeKind.Utc), date.Value);
            Assert.Equal(DateTimeKind.Utc, ((DateTime)date.Value!).Kind);
            Assert.Equal(new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc), Complete(new LiteralValue(LiteralType.DateTime, "1/31/2026")).Value);

            var user = Complete(new LiteralValue(LiteralType.EntityReference, UserId.ToString(), "systemuser"));
            Assert.Equal(new RecordId("systemuser", UserId), user.Value);

            Assert.Same(EvaluatedValue.Null, Complete(new LiteralValue(LiteralType.Null, null)));
        }

        [Theory]
        [InlineData(LiteralType.Other, "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee", null)]
        [InlineData(LiteralType.Integer, "12.5", null)]
        [InlineData(LiteralType.Boolean, "maybe", null)]
        [InlineData(LiteralType.DateTime, "2026, 2, 30", null)]
        [InlineData(LiteralType.EntityReference, "not a guid", "systemuser")]
        [InlineData(LiteralType.EntityReference, "dddddddd-1111-4222-8333-444444444444", null)]
        public void Unreadable_literal_requires_input(LiteralType type, string text, string? entity)
        {
            var result = Evaluate(new LiteralValue(type, text, entity));

            Assert.Equal(EvaluationStatus.InputRequired, result.Status);
            Assert.Equal(EvaluationReason.UnsupportedLiteral, result.Reason);
            Assert.Contains(text, result.Message);
        }

        [Fact]
        public void Null_expression_is_not_set_and_null_source_throws()
        {
            var result = ValueEvaluator.Evaluate(null, new FakeRecordValueSource(), Options);

            Assert.Equal(EvaluationStatus.NotSet, result.Status);
            Assert.False(result.IsComplete);
            Assert.Null(result.Value);
            Assert.Throws<ArgumentNullException>(() => ValueEvaluator.Evaluate(new LiteralValue(LiteralType.String, "x"), null!));
        }

        [Theory]
        [InlineData("fr-FR")]
        [InlineData("en-US")]
        public void Results_do_not_depend_on_the_current_culture(string culture)
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
            try
            {
                Assert.Equal(1234.56m, Complete(new LiteralValue(LiteralType.Decimal, "1234.56")).Value);
                Assert.Equal(0.25d, Complete(new LiteralValue(LiteralType.Double, "0.25")).Value);
                Assert.Equal(new DateTime(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc), Complete(new LiteralValue(LiteralType.DateTime, "3/4/2026")).Value);

                var text = new TextTemplate(new ValueExpression[]
                {
                    new LiteralValue(LiteralType.String, "Amount "), new LiteralValue(LiteralType.Decimal, "1234.5"),
                    new LiteralValue(LiteralType.String, " on "), new CurrentTimeValue(),
                });
                Assert.Equal("Amount 1234.5 on 12/21/2026 09:30:00", Complete(text).Value);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Text_uses_the_format_provider_of_the_options()
        {
            var text = new TextTemplate(new ValueExpression[] { new LiteralValue(LiteralType.Decimal, "1234.5") });

            var result = ValueEvaluator.Evaluate(text, new FakeRecordValueSource(), new EvaluationOptions { Now = Now, FormatProvider = new CultureInfo("fr-FR") });

            Assert.Equal("1234,5", result.Value!.Value);
        }

        [Fact]
        public void Text_uses_labels_of_choices_and_lookups_and_empty_text_for_null()
        {
            var source = new FakeRecordValueSource()
                .Primary("industrycode", EvaluatedValue.FromOptionSet(7, "Consulting"))
                .Primary("primarycontactid", EvaluatedValue.FromEntityReference("contact", Guid.NewGuid(), "Nancy Davolio"))
                .Primary("fax", EvaluatedValue.Null);
            var text = new TextTemplate(new ValueExpression[]
            {
                Field("industrycode"), new LiteralValue(LiteralType.String, " / "), Field("primarycontactid"),
                new LiteralValue(LiteralType.String, " / fax: "), Field("fax"), new LiteralValue(LiteralType.String, "."),
            });

            var result = ValueEvaluator.Evaluate(text, source, Options);

            Assert.Equal("Consulting / Nancy Davolio / fax: .", result.Value!.Value);
        }

        [Fact]
        public void First_non_null_skips_null_values()
        {
            var source = new FakeRecordValueSource().Primary("fax", EvaluatedValue.Null).Primary("telephone1", EvaluatedValue.FromString("555-0100"));

            Assert.Equal("555-0100", ValueEvaluator.Evaluate(new FirstNonNullValue(new[] { Field("fax"), Field("telephone1") }), source, Options).Value!.Value);
            Assert.Same(EvaluatedValue.Null, ValueEvaluator.Evaluate(new FirstNonNullValue(new[] { Field("fax") }), source, Options).Value);
        }

        [Fact]
        public void First_non_null_requires_input_when_an_earlier_candidate_does()
        {
            var source = new FakeRecordValueSource().Primary("telephone1", EvaluatedValue.FromString("555-0100"));
            var value = new FirstNonNullValue(new ValueExpression[] { new StepOutputValue("CustomActivityStep1", "Phone"), Field("telephone1") });

            var result = ValueEvaluator.Evaluate(value, source, Options);

            Assert.Equal(EvaluationReason.StepOutput, result.Reason);
        }

        [Theory]
        [InlineData("Add", ValueKind.Integer, 7, ValueKind.Integer, 2, ValueKind.Integer, 9)]
        [InlineData("Subtract", ValueKind.Integer, 7, ValueKind.Integer, 2, ValueKind.Integer, 5)]
        [InlineData("Multiply", ValueKind.Integer, 7, ValueKind.Integer, 2, ValueKind.Integer, 14)]
        [InlineData("Divide", ValueKind.Integer, 7, ValueKind.Integer, 2, ValueKind.Decimal, 3.5)]
        [InlineData("Divide", ValueKind.Integer, 6, ValueKind.Integer, 3, ValueKind.Decimal, 2)]
        [InlineData("Add", ValueKind.Integer, 7, ValueKind.Decimal, 0.5, ValueKind.Decimal, 7.5)]
        [InlineData("Add", ValueKind.Decimal, 1.25, ValueKind.Integer, 2, ValueKind.Decimal, 3.25)]
        [InlineData("Subtract", ValueKind.Decimal, 1.25, ValueKind.Decimal, 0.25, ValueKind.Decimal, 1)]
        [InlineData("Multiply", ValueKind.Decimal, 1.5, ValueKind.Integer, 3, ValueKind.Decimal, 4.5)]
        [InlineData("Divide", ValueKind.Decimal, 1, ValueKind.Integer, 4, ValueKind.Decimal, 0.25)]
        [InlineData("Add", ValueKind.Double, 1.5, ValueKind.Integer, 1, ValueKind.Double, 2.5)]
        [InlineData("Subtract", ValueKind.Double, 1.5, ValueKind.Double, 0.5, ValueKind.Double, 1)]
        [InlineData("Multiply", ValueKind.Double, 1.5, ValueKind.Double, 2, ValueKind.Double, 3)]
        [InlineData("Divide", ValueKind.Double, 3, ValueKind.Integer, 2, ValueKind.Double, 1.5)]
        [InlineData("Add", ValueKind.Money, 100, ValueKind.Money, 0.5, ValueKind.Money, 100.5)]
        [InlineData("Subtract", ValueKind.Money, 100, ValueKind.Integer, 1, ValueKind.Money, 99)]
        [InlineData("Multiply", ValueKind.Money, 100, ValueKind.Integer, 2, ValueKind.Money, 200)]
        [InlineData("Divide", ValueKind.Money, 100, ValueKind.Decimal, 8, ValueKind.Money, 12.5)]
        public void Arithmetic_keeps_the_kind_of_the_first_operand(string @operator, ValueKind leftKind, double left, ValueKind rightKind, double right, ValueKind kind, double expected)
        {
            var result = Evaluate(new OperationValue(@operator, new[] { Number(leftKind, left), Number(rightKind, right) }));

            Assert.Equal(kind, result.Value!.Kind);
            Assert.Equal(expected, System.Convert.ToDouble(result.Value.Value, CultureInfo.InvariantCulture));
        }

        [Theory]
        [InlineData(ValueKind.Integer)]
        [InlineData(ValueKind.Decimal)]
        [InlineData(ValueKind.Double)]
        [InlineData(ValueKind.Money)]
        public void Division_by_zero_requires_input(ValueKind kind)
        {
            var result = Evaluate(new OperationValue("Divide", new[] { Number(kind, 1), Number(kind, 0) }));

            Assert.Equal(EvaluationReason.DivisionByZero, result.Reason);
        }

        [Fact]
        public void Null_operand_requires_input()
        {
            var source = new FakeRecordValueSource().Primary("numberofemployees", EvaluatedValue.Null);

            var result = ValueEvaluator.Evaluate(new OperationValue("Add", new ValueExpression[] { Field("numberofemployees"), Number(ValueKind.Integer, 1) }), source, Options);

            Assert.Equal(EvaluationReason.NullOperand, result.Reason);
        }

        [Fact]
        public void Unknown_operator_text_operand_and_operand_count_require_input()
        {
            var unknown = Evaluate(new OperationValue("Modulo", new[] { Number(ValueKind.Integer, 7), Number(ValueKind.Integer, 2) }));
            Assert.Equal(EvaluationReason.UnsupportedOperator, unknown.Reason);
            Assert.Contains("Modulo", unknown.Message);

            var text = Evaluate(new OperationValue("Multiply", new ValueExpression[] { new LiteralValue(LiteralType.String, "two"), Number(ValueKind.Integer, 2) }));
            Assert.Equal(EvaluationReason.InvalidOperands, text.Reason);

            var single = Evaluate(new OperationValue("Add", new[] { Number(ValueKind.Integer, 2) }));
            Assert.Equal(EvaluationReason.InvalidOperands, single.Reason);
        }

        [Fact]
        public void Overflow_requires_input()
        {
            var maximum = new LiteralValue(LiteralType.Money, decimal.MaxValue.ToString(CultureInfo.InvariantCulture));

            var result = Evaluate(new OperationValue("Multiply", new[] { maximum, Number(ValueKind.Integer, 2) }));

            Assert.Equal(EvaluationReason.InvalidOperands, result.Reason);
        }

        [Fact]
        public void Date_plus_a_duration_uses_calendar_arithmetic()
        {
            var januaryEnd = new LiteralValue(LiteralType.DateTime, "2026, 1, 31, 10, 0, 0");

            var oneMonth = Complete(new OperationValue("Add", new ValueExpression[] { januaryEnd, new DurationValue(0, 1, 0, 0, 0) }));
            var mixed = Complete(new OperationValue("Add", new ValueExpression[] { januaryEnd, new DurationValue(1, 1, 1, 2, 30) }));

            Assert.Equal(new DateTime(2026, 2, 28, 10, 0, 0, DateTimeKind.Utc), oneMonth.Value);
            // Years, then months, then days, hours and minutes: 2027-01-31, 2027-02-28, 2027-03-01 12:30.
            Assert.Equal(new DateTime(2027, 3, 1, 12, 30, 0, DateTimeKind.Utc), mixed.Value);
        }

        [Theory]
        [InlineData("Subtract")]
        [InlineData("AddMinutes")]
        [InlineData("AddHours")]
        [InlineData("AddDays")]
        [InlineData("AddWeeks")]
        [InlineData("AddMonths")]
        [InlineData("AddYears")]
        [InlineData("SubtractMinutes")]
        [InlineData("SubtractHours")]
        [InlineData("SubtractDays")]
        [InlineData("SubtractWeeks")]
        [InlineData("SubtractMonths")]
        [InlineData("SubtractYears")]
        public void Date_operators_not_confirmed_in_the_designer_require_input(string @operator)
        {
            var date = new LiteralValue(LiteralType.DateTime, "2026, 1, 31");
            ValueExpression amount = @operator == "Subtract" ? new DurationValue(0, 0, 1, 0, 0) : Number(ValueKind.Integer, 2);

            var result = Evaluate(new OperationValue(@operator, new[] { date, amount }));

            Assert.Equal(EvaluationReason.UnsupportedOperator, result.Reason);
            Assert.Contains(@operator, result.Message);
        }

        [Fact]
        public void Date_with_a_number_or_duration_first_requires_input()
        {
            var date = new LiteralValue(LiteralType.DateTime, "2026, 1, 31");

            Assert.Equal(EvaluationReason.UnsupportedOperator, Evaluate(new OperationValue("Add", new ValueExpression[] { date, Number(ValueKind.Integer, 2) })).Reason);
            Assert.Equal(EvaluationReason.UnsupportedOperator, Evaluate(new OperationValue("Add", new ValueExpression[] { new DurationValue(0, 0, 1, 0, 0), date })).Reason);
        }

        [Fact]
        public void Current_time_and_duration()
        {
            Assert.Equal(Now, Complete(new CurrentTimeValue()).Value);
            var duration = Complete(new DurationValue(0, 0, 1, 2, 0));
            Assert.Equal(ValueKind.Duration, duration.Kind);
            Assert.Equal("1 day 2 hours", duration.DisplayText);
        }

        [Fact]
        public void Default_execution_time_is_now_in_utc()
        {
            var before = DateTime.UtcNow;

            var value = (DateTime)ValueEvaluator.Evaluate(new CurrentTimeValue(), new FakeRecordValueSource()).Value!.Value!;

            Assert.Equal(DateTimeKind.Utc, value.Kind);
            Assert.InRange(value, before, DateTime.UtcNow);
        }

        [Fact]
        public void Records_created_by_a_step_and_unknown_records_never_call_the_source()
        {
            var source = new FakeRecordValueSource(fallback: (r, a) => EvaluatedValue.FromString("called"));

            var created = ValueEvaluator.Evaluate(new FieldValue(RecordReference.CreatedBy("CreateStep2", "task"), "subject"), source, Options);
            var unknown = ValueEvaluator.Evaluate(new FieldValue(RecordReference.Unknown("SomethingElse", null), "name"), source, Options);

            Assert.Equal(EvaluationReason.RecordCreatedByStep, created.Reason);
            Assert.Contains("CreateStep2", created.Message);
            Assert.Equal(EvaluationReason.UnknownRecord, unknown.Reason);
            Assert.Empty(source.Calls);
        }

        [Fact]
        public void Related_record_value_is_read_from_the_source()
        {
            var related = RecordReference.Related("primarycontactid", "contact");
            var source = new FakeRecordValueSource().Set(related, "fullname", EvaluatedValue.FromString("Nancy Davolio"));

            var result = ValueEvaluator.Evaluate(new FieldValue(related, "fullname"), source, Options);

            Assert.Equal("Nancy Davolio", result.Value!.Value);
            Assert.Equal(related, Assert.Single(source.Calls).Record);
        }

        [Fact]
        public void Unavailable_value_names_the_record_and_the_column()
        {
            var related = RecordReference.Related("primarycontactid", "contact");

            var result = ValueEvaluator.Evaluate(new FieldValue(related, "fullname"), FakeRecordValueSource.Unavailable(), Options);

            Assert.Equal(EvaluationReason.ValueUnavailable, result.Reason);
            Assert.Contains("fullname", result.Message);
            Assert.Contains("primarycontactid", result.Message);
        }

        [Fact]
        public void Unknown_expression_quotes_it()
        {
            var result = Evaluate(new UnknownValue("Foo(Bar)"));

            Assert.Equal(EvaluationReason.UnknownExpression, result.Reason);
            Assert.Contains("Foo(Bar)", result.Message);
        }

        [Fact]
        public void Party_list_of_records_and_of_something_else()
        {
            var contact = Guid.NewGuid();
            var source = new FakeRecordValueSource().Primary("primarycontactid", EvaluatedValue.FromEntityReference("contact", contact, "Nancy"));
            var user = new LiteralValue(LiteralType.EntityReference, UserId.ToString(), "systemuser");

            var list = ValueEvaluator.Evaluate(new PartyListValue(new ValueExpression[] { user, Field("primarycontactid") }), source, Options);
            var text = ValueEvaluator.Evaluate(new PartyListValue(new ValueExpression[] { user, new LiteralValue(LiteralType.String, "someone@example.com") }), source, Options);

            Assert.Equal(new[] { new RecordId("systemuser", UserId), new RecordId("contact", contact) }, (IReadOnlyList<RecordId>)list.Value!.Value!);
            Assert.Equal(EvaluationStatus.InputRequired, text.Status);
        }

        [Fact]
        public void Allowed_conversions()
        {
            AssertConverted(EvaluatedValue.FromInteger(5), ValueKind.Decimal, 5m);
            AssertConverted(EvaluatedValue.FromInteger(5), ValueKind.Double, 5d);
            AssertConverted(EvaluatedValue.FromInteger(5), ValueKind.Money, 5m);
            AssertConverted(EvaluatedValue.FromInteger(5), ValueKind.OptionSet, 5);
            AssertConverted(EvaluatedValue.FromDecimal(2.5m), ValueKind.Money, 2.5m);
            AssertConverted(EvaluatedValue.FromDecimal(2.5m), ValueKind.Double, 2.5d);
            AssertConverted(EvaluatedValue.FromMoney(2.5m), ValueKind.Decimal, 2.5m);
            AssertConverted(EvaluatedValue.FromOptionSet(3, "Third"), ValueKind.Integer, 3);
            AssertConverted(EvaluatedValue.FromOptionSet(3, "Third"), ValueKind.String, "Third");
            AssertConverted(EvaluatedValue.FromEntityReference("contact", UserId, "Nancy"), ValueKind.String, "Nancy");
            AssertConverted(EvaluatedValue.FromDecimal(2.5m), ValueKind.String, "2.5");
            AssertConverted(EvaluatedValue.FromBoolean(true), ValueKind.String, "True");
            AssertConverted(EvaluatedValue.FromString("same"), ValueKind.String, "same");

            Assert.True(EvaluatedValue.Null.TryConvert(ValueKind.DateTime, out var fromNull));
            Assert.Same(EvaluatedValue.Null, fromNull);
        }

        [Theory]
        [InlineData(ValueKind.DateTime)]
        [InlineData(ValueKind.Integer)]
        [InlineData(ValueKind.EntityReference)]
        public void Refused_conversions(ValueKind target)
        {
            Assert.False(EvaluatedValue.FromBoolean(true).TryConvert(target, out var converted));
            Assert.Null(converted);
        }

        [Fact]
        public void Money_to_double_and_double_to_decimal_are_refused()
        {
            Assert.False(EvaluatedValue.FromMoney(1m).TryConvert(ValueKind.Double, out _));
            Assert.False(EvaluatedValue.FromDouble(1d).TryConvert(ValueKind.Decimal, out _));
        }

        [Fact]
        public void Nested_input_required_propagates_reason_and_message()
        {
            var text = new TextTemplate(new ValueExpression[] { new LiteralValue(LiteralType.String, "Discount: "), new StepOutputValue("CustomActivityStep3", "DiscountRate") });
            var value = new FirstNonNullValue(new ValueExpression[] { text, new LiteralValue(LiteralType.String, "none") });

            var result = Evaluate(value);

            Assert.Equal(EvaluationReason.StepOutput, result.Reason);
            Assert.Contains("CustomActivityStep3", result.Message);
            Assert.Contains("DiscountRate", result.Message);
        }

        private static void AssertConverted(EvaluatedValue value, ValueKind target, object expected)
        {
            Assert.True(value.TryConvert(target, out var converted), value + " to " + target);
            Assert.Equal(target, converted!.Kind);
            Assert.Equal(expected, converted.Value);
        }

        private static FieldValue Field(string attribute) => new FieldValue(Primary, attribute);

        private static LiteralValue Number(ValueKind kind, double value)
        {
            var text = value.ToString("R", CultureInfo.InvariantCulture);
            switch (kind)
            {
                case ValueKind.Integer: return new LiteralValue(LiteralType.Integer, text);
                case ValueKind.Decimal: return new LiteralValue(LiteralType.Decimal, text);
                case ValueKind.Money: return new LiteralValue(LiteralType.Money, text);
                default: return new LiteralValue(LiteralType.Double, text);
            }
        }

        private static EvaluationResult Evaluate(ValueExpression expression) => ValueEvaluator.Evaluate(expression, new FakeRecordValueSource(), Options);

        private static EvaluatedValue Complete(ValueExpression expression)
        {
            var result = Evaluate(expression);
            Assert.True(result.IsComplete, result.ToString());
            Assert.Null(result.Message);
            return result.Value!;
        }
    }
}

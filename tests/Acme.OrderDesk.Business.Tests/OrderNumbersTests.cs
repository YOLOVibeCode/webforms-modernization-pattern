using System;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-15.</summary>
    public class OrderNumbersTests
    {
        private readonly SequencesInMemory _source = new SequencesInMemory();

        [Fact]
        public void One_up_from_the_highest_number_of_the_month()
        {
            // From the clock of the golden case "A customer already over the credit limit": the
            // seeded December orders end at SO-202612-0007, and the order saved at 2026-12-20
            // 23:02:38 got SO-202612-0008.
            _source.Highest["SO-202612-"] = 7;

            string number = new OrderNumbers(_source, new FixedCulture()).Next(new DateTime(2026, 12, 20, 23, 2, 38));

            Assert.Equal("SO-202612-0008", number);
            Assert.Equal(new[] { "SO-202612-" }, _source.Asked);
        }

        [Fact]
        public void Two_orders_numbered_before_either_is_saved_get_the_same_number()
        {
            // Written from the code: the next number is read, not reserved (findings.md).
            _source.Highest["SO-202612-"] = 7;
            var numbers = new OrderNumbers(_source, new FixedCulture());
            var placed = new DateTime(2026, 12, 20, 23, 2, 38);

            Assert.Equal(numbers.Next(placed), numbers.Next(placed));
        }

        [Fact]
        public void The_first_order_of_a_month_is_0001()
        {
            // Written from the code: a CI run cannot choose the month it runs in.
            Assert.Equal("SO-202701-0001", new OrderNumbers(_source, new FixedCulture()).Next(new DateTime(2027, 1, 1, 0, 0, 0)));
        }

        [Fact]
        public void The_year_and_month_are_written_in_the_site_s_calendar()
        {
            // Written from the code: the month comes from the site's culture. Thai uses the
            // Buddhist calendar, in which 2026 is 2569. The site runs in en-US.
            _source.Highest["SO-256912-"] = 7;

            Assert.Equal("SO-256912-0008", new OrderNumbers(_source, new FixedCulture("th-TH")).Next(new DateTime(2026, 12, 20, 23, 2, 38)));
        }
    }
}

using System.Collections.Generic;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-13. The examples are golden cases in order-entry.json.</summary>
    public class CreditCheckTests
    {
        private readonly ICreditCheck _credit = new CreditCheck(new BalancesInMemory());

        [Fact]
        public void A_customer_already_over_the_limit()
        {
            // O'Brien Builders: $1,610.10 open against a $1,500.00 limit; a $20.45 order went on hold.
            CreditDecision decision = _credit.Check(7, 1500m, 20.45m);

            Assert.True(decision.OverLimit);
            Assert.Equal(1610.10m, decision.OpenBalance);
            Assert.Equal(1500m, decision.CreditLimit);
        }

        [Fact]
        public void An_order_that_takes_a_customer_over_the_limit()
        {
            // Oak-Ridge Tools: $280.83 open, a $2,500.00 limit and a $2,268.25 order.
            CreditDecision decision = _credit.Check(3, 2500m, 2268.25m);

            Assert.True(decision.OverLimit);
            Assert.Equal(280.83m, decision.OpenBalance);
        }

        [Fact]
        public void An_order_that_stays_under_the_limit()
        {
            // Oak-Ridge Tools again, with a $2,001.39 order: saved as NEW.
            Assert.False(_credit.Check(3, 2500m, 2001.39m).OverLimit);
        }

        [Fact]
        public void Exactly_at_the_limit_is_not_over_it()
        {
            // Written from the code: the check is "more than", not "at least".
            var credit = new CreditCheck(new BalancesInMemory(new Dictionary<int, decimal> { { 9, 400m } }));

            Assert.False(credit.Check(9, 1000m, 600m).OverLimit);
            Assert.True(credit.Check(9, 1000m, 600.01m).OverLimit);
        }
    }
}

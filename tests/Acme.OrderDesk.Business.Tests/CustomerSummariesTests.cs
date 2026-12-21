using System.Collections.Generic;
using System.Globalization;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-3 and ENTRY-4. The examples are the golden case "Choosing each customer shows their terms".</summary>
    public class CustomerSummariesTests
    {
        private readonly ICustomerSummary _summaries = new CustomerSummaries(new CustomersInMemory(), new BalancesInMemory());

        [Theory]
        [InlineData(1, "GOLD", "10000", "0", false, "TX")]
        [InlineData(2, "SILVER", "5000", "511.82", false, "CA")]
        [InlineData(3, "BRONZE", "2500", "280.83", false, "NY")]
        [InlineData(4, "BRONZE", "3000", "0", false, "FL")]
        [InlineData(5, "SILVER", "20000", "0", true, "TX")]
        [InlineData(6, "GOLD", "8000", "0", false, "AK")]
        [InlineData(7, "BRONZE", "1500", "1610.10", false, "OR")]
        public void Each_customer_s_terms(int customerId, string tier, string creditLimit, string openBalance, bool taxExempt, string shipState)
        {
            CustomerSummary summary = _summaries.For(customerId);

            Assert.Equal(tier, summary.Tier);
            Assert.Equal(decimal.Parse(creditLimit, CultureInfo.InvariantCulture), summary.CreditLimit);
            Assert.Equal(decimal.Parse(openBalance, CultureInfo.InvariantCulture), summary.OpenBalance);
            Assert.Equal(taxExempt, summary.TaxExempt);
            Assert.Equal(shipState, summary.ShipState);
        }

        [Theory]
        // Written from the code: no seeded active customer lives outside the ten states.
        [InlineData("NV")]
        [InlineData("tx")]
        [InlineData("")]
        [InlineData(null)]
        public void A_home_state_an_order_cannot_ship_to_selects_nothing(string state)
        {
            var customers = new CustomersInMemory(new List<Customer> { new Customer { Id = 9, Tier = "BRONZE", State = state } });
            var summaries = new CustomerSummaries(customers, new BalancesInMemory(new Dictionary<int, decimal> { { 9, 0m } }));

            Assert.Null(summaries.For(9).ShipState);
        }

        [Fact]
        public void The_open_statuses_are_new_on_hold_and_approved()
        {
            Assert.Equal(new[] { "NEW", "HOLD", "APPROVED" }, OrderStatus.Open);
        }
    }
}

using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class CustomerLookupTests : SeededDatabase
    {
        private readonly ICustomerLookup _customers = new CustomerLookup();

        [Fact]
        public void Finds_a_customer_as_the_seed_wrote_it()
        {
            Customer customer = _customers.Find(2);

            Assert.Equal(2, customer.Id);
            Assert.Equal("Caf\u00e9 Royale Supply", customer.Name);
            Assert.Equal("purchasing@caferoyale.example", customer.Email);
            Assert.Equal("SILVER", customer.Tier);
            Assert.Equal("CA", customer.State);
            Assert.False(customer.TaxExempt);
            Assert.Equal(5000m, customer.CreditLimit);
        }

        [Fact]
        public void Reads_tax_exempt()
        {
            Assert.True(_customers.Find(5).TaxExempt);
        }

        [Fact]
        public void Finds_a_closed_account_too()
        {
            Customer customer = _customers.Find(8);

            Assert.Equal("Zenith Lumber (closed account)", customer.Name);
            Assert.Equal(0m, customer.CreditLimit);
        }
    }
}

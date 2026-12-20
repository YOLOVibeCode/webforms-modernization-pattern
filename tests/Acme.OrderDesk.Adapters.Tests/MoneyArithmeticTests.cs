using Acme.Common;
using Acme.OrderDesk.Adapters;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class MoneyArithmeticTests
    {
        private readonly MoneyArithmetic _money = new MoneyArithmetic();

        [Theory]
        [InlineData("332.025")]
        [InlineData("0.005")]
        [InlineData("-0.005")]
        [InlineData("2.344")]
        [InlineData("1626.9225")]
        public void Rounds_money_as_the_shared_library_does(string amount)
        {
            decimal value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(Money.RoundCurrency(value), ((ICurrencyRounding)_money).RoundCurrency(value));
        }
    }
}

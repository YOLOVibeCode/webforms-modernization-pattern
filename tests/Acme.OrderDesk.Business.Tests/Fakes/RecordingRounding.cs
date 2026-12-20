using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Keeps every amount it is asked to round and answers with a value set by the test.</summary>
    internal sealed class RecordingRounding : ICurrencyRounding
    {
        public readonly List<decimal> Asked = new List<decimal>();

        public decimal Answer { get; set; }

        public decimal RoundCurrency(decimal amount)
        {
            Asked.Add(amount);
            return Answer;
        }
    }
}

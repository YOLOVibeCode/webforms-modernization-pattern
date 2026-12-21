using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderEntry.btnSubmit_Click</c>.</summary>
    public sealed class OrderNumbers : IOrderNumbers
    {
        private readonly IOrderNumberSource _source;
        private readonly ISiteCulture _culture;

        public OrderNumbers(IOrderNumberSource source, ISiteCulture culture)
        {
            _source = source;
            _culture = culture;
        }

        public string Next(DateTime placed)
        {
            // next order number for the month: SO-yyyyMM-nnnn
            string prefix = "SO-" + placed.ToString("yyyyMM", _culture.Culture) + "-";
            int next = _source.HighestSequence(prefix) + 1;
            return prefix + next.ToString("0000", _culture.Culture);
        }
    }
}

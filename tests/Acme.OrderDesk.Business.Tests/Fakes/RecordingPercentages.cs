using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Keeps every percentage it is asked for and answers with a value set by the test.</summary>
    internal sealed class RecordingPercentages : IPercentages
    {
        public readonly List<string> Asked = new List<string>();

        public decimal Answer { get; set; }

        public decimal PercentOf(decimal amount, decimal percent)
        {
            Asked.Add(percent.ToString(System.Globalization.CultureInfo.InvariantCulture) + "% of " + amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return Answer;
        }
    }
}

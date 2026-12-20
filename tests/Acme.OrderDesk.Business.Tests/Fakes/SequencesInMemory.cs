using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>The highest sequence for each prefix, set by the test; records the prefixes asked for.</summary>
    internal sealed class SequencesInMemory : IOrderNumberSource
    {
        public readonly Dictionary<string, int> Highest = new Dictionary<string, int>();
        public readonly List<string> Asked = new List<string>();

        public int HighestSequence(string prefix)
        {
            Asked.Add(prefix);
            int highest;
            return Highest.TryGetValue(prefix, out highest) ? highest : 0;
        }
    }
}

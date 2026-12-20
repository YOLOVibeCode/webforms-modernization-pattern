using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Open balances held in a dictionary; the seeded ones unless the test gives others.</summary>
    internal sealed class BalancesInMemory : IOpenBalances
    {
        public readonly Dictionary<int, decimal> Balances;

        public BalancesInMemory()
            : this(Seeded.OpenBalances())
        {
        }

        public BalancesInMemory(Dictionary<int, decimal> balances)
        {
            Balances = balances;
        }

        public decimal OpenBalance(int customerId)
        {
            return Balances[customerId];
        }
    }
}

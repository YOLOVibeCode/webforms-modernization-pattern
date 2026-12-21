using System;
using System.Collections.Generic;
using System.Linq;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>Default.Page_Load</c>, which worked out each row and then filtered and sorted them
    /// with a DataView. The sort is stable, as the DataView's was: rows with the same share keep the
    /// database's order.
    /// </summary>
    public sealed class CreditWatch : ICreditWatch
    {
        private readonly ICreditExposure _exposure;

        public CreditWatch(ICreditExposure exposure)
        {
            _exposure = exposure;
        }

        public IList<CreditWatchRow> Rows()
        {
            var rows = new List<CreditWatchRow>();
            foreach (CustomerExposure customer in _exposure.ActiveCustomers())
            {
                decimal limit = customer.CreditLimit;
                decimal balance = customer.OpenBalance;
                decimal used = limit == 0 ? 0 : Math.Round(balance / limit * 100, 1);
                rows.Add(new CreditWatchRow
                {
                    Name = customer.Name,
                    CreditLimit = limit,
                    OpenBalance = balance,
                    Used = used,
                    Flag = used > 100 ? CreditFlag.OverLimit : (used >= 80 ? CreditFlag.NearLimit : CreditFlag.None),
                });
            }
            return rows.Where(r => r.OpenBalance > 0).OrderByDescending(r => r.Used).ToList();
        }
    }
}

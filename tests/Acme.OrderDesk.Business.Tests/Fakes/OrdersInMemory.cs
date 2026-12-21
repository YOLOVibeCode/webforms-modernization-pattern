using System;
using System.Collections.Generic;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>
    /// A search over a list of orders, the seeded ones as the golden cases recorded them on
    /// 2026-12-20, newest first; or a search that fails the way the test says. Records what it was asked.
    /// </summary>
    internal sealed class OrdersInMemory : IOrderSearch, IOrderCsv
    {
        public List<OrderRow> Orders = new List<OrderRow>
        {
            new OrderRow { Id = 7, OrderNumber = "SO-202612-0007", OrderDate = "2026-12-19 23:02:34", Customer = "O'Brien Builders", Status = "HOLD", Total = 1281.65m, Notes = "Second order this month. Check with credit." },
            new OrderRow { Id = 6, OrderNumber = "SO-202612-0006", OrderDate = "2026-12-18 23:02:34", Customer = "Caf\u00e9 Royale Supply", Status = "APPROVED", Total = 511.82m, Notes = "" },
            new OrderRow { Id = 5, OrderNumber = "SO-202612-0005", OrderDate = "2026-12-14 23:02:34", Customer = "Oak-Ridge Tools", Status = "NEW", Total = 280.83m, Notes = "Leave at loading dock B.\r\nCall Dana before delivery." },
            new OrderRow { Id = 4, OrderNumber = "SO-202612-0004", OrderDate = "2026-12-11 23:02:34", Customer = "O'Brien Builders", Status = "APPROVED", Total = 328.45m, Notes = "" },
            new OrderRow { Id = 3, OrderNumber = "SO-202611-0003", OrderDate = "2026-11-29 23:02:34", Customer = "Baker & Sons Hardware", Status = "SHIPPED", Total = 278.33m, Notes = "" },
            new OrderRow { Id = 2, OrderNumber = "SO-202611-0002", OrderDate = "2026-11-20 23:02:34", Customer = "St. Mary's School District", Status = "CANCELLED", Total = 1484.10m, Notes = "Cancelled by the district: budget freeze." },
            new OrderRow { Id = 1, OrderNumber = "SO-202611-0001", OrderDate = "2026-11-10 23:02:34", Customer = "Baker & Sons Hardware", Status = "SHIPPED", Total = 551.89m, Notes = "" },
        };

        public byte[] File = { 1, 2, 3 };
        public Exception Failure;
        public readonly List<string> Asked = new List<string>();

        public IList<OrderRow> Find(string status, string nameContains)
        {
            Asked.Add("find [" + status + "] [" + nameContains + "]");
            if (Failure != null) throw Failure;
            return Orders.Where(o => status == "" || o.Status == status).ToList();
        }

        public byte[] Export(string status, string nameContains)
        {
            Asked.Add("export [" + status + "] [" + nameContains + "]");
            if (Failure != null) throw Failure;
            return File;
        }
    }
}

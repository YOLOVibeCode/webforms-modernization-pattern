using System;
using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>Orders.LoadOrders</c>, <c>BindOrders</c>, <c>gvOrders_RowDataBound</c> and
    /// <c>btnExport_Click</c>. The words of the flags, their styles and the notes column stay in the page.
    /// </summary>
    public sealed class OrderList : IOrderList
    {
        private readonly IOrderSearch _search;
        private readonly IOrderCsv _csv;
        private readonly IListSettings _settings;
        private readonly IClock _clock;
        private readonly ISiteCulture _culture;
        private readonly IFailureLog _log;

        public OrderList(IOrderSearch search, IOrderCsv csv, IListSettings settings, IClock clock, ISiteCulture culture, IFailureLog log)
        {
            _search = search;
            _csv = csv;
            _settings = settings;
            _clock = clock;
            _culture = culture;
            _log = log;
        }

        public OrderListResult Find(string status, string nameContains)
        {
            IList<OrderRow> orders;
            try
            {
                orders = _search.Find(status, nameContains);
            }
            catch (Exception ex)
            {
                _log.Error("Order search failed", ex);
                return OrderListResult.Failed(ex.Message);
            }

            decimal openValue = 0;
            var rows = new List<OrderListRow>();
            foreach (OrderRow order in orders)
            {
                if (OrderStatus.Open.Contains(order.Status))
                    openValue += order.Total;
                rows.Add(Flagged(order));
            }
            return OrderListResult.Found(rows, openValue);
        }

        /// <summary>
        /// The page caught a failure of the search only; here the call that fails also writes the
        /// file. Writing a table the search returned cannot fail, so nothing else is caught.
        /// </summary>
        public CsvResult Export(string status, string nameContains)
        {
            try
            {
                return CsvResult.Done(_csv.Export(status, nameContains));
            }
            catch (Exception ex)
            {
                _log.Error("Order search failed", ex);
                return CsvResult.Failed(ex.Message);
            }
        }

        private OrderListRow Flagged(OrderRow order)
        {
            string status = order.Status;
            DateTime placed = DateTime.Parse(order.OrderDate, _culture.Culture);

            // flags the desk works from every morning
            OrderFlag flag = OrderFlag.None;
            int staleAfter = _settings.StaleAfterDays;
            double age = (_clock.Now - placed).TotalDays;
            if (status == "HOLD")
                flag = OrderFlag.CreditHold;
            else if (status == "NEW" && age > staleAfter)
                flag = OrderFlag.Stale;
            else if (status == "APPROVED" && age > staleAfter * 2)
                flag = OrderFlag.LateToShip;
            else if (status == "CANCELLED")
                flag = OrderFlag.Cancelled;

            return new OrderListRow
            {
                Id = order.Id,
                OrderNumber = order.OrderNumber,
                Placed = placed,
                Customer = order.Customer,
                Status = status,
                Total = order.Total,
                Notes = order.Notes,
                Flag = flag,
                AgeDays = (int)age,
            };
        }
    }
}

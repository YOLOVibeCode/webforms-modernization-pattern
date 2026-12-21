using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Orders.gvOrders_RowDataBound</c>: the appSetting Orders.StaleAfterDays, 3 when it is missing or not a number.</summary>
    public sealed class ListSettings : IListSettings
    {
        public int StaleAfterDays
        {
            get { return AppConfig.GetInt("Orders.StaleAfterDays", 3); }
        }
    }
}

using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>Moved from <c>Default.Page_Load</c>: the appSetting Inventory.LowStockThreshold, 10 when it is missing or not a number.</summary>
    public sealed class StockSettings : IStockSettings
    {
        public int LowStockThreshold
        {
            get { return AppConfig.GetInt("Inventory.LowStockThreshold", 10); }
        }
    }
}

using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>DASH-5.</summary>
    public class ReorderListTests
    {
        private readonly DashboardInMemory _store = new DashboardInMemory();

        [Fact]
        public void The_low_stock_list_the_dashboard_showed()
        {
            // The golden case "The dashboard": a threshold of 10.
            var rows = new ReorderList(_store, _store).Rows();

            Assert.Equal(new[] { "TL-2003", "CL-9002" }, rows.Select(r => r.Sku).ToArray());
            Assert.Equal(new[] { 6, 8 }, rows.Select(r => r.UnitsInStock).ToArray());
            Assert.Equal(new[] { 24, 22 }, rows.Select(r => r.Reorder).ToArray());
            Assert.Equal("Laser Level", rows[0].Name);
            Assert.Equal(new[] { 10 }, _store.ThresholdsAsked.ToArray());
        }

        [Fact]
        public void The_threshold_comes_from_the_settings()
        {
            _store.LowStockThreshold = 50;

            var rows = new ReorderList(_store, _store).Rows();

            Assert.Equal(new[] { 50 }, _store.ThresholdsAsked.ToArray());
            Assert.Equal(new[] { "TL-2003", "CL-9002", "TL-2001" }, rows.Select(r => r.Sku).ToArray());
            Assert.Equal(new[] { 144, 142, 110 }, rows.Select(r => r.Reorder).ToArray());
        }
    }
}

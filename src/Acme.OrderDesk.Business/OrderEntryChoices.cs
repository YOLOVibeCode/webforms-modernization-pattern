using System.Collections.Generic;
using System.Linq;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Moved from <c>OrderEntry.Page_Load</c>, which sorted the customers with a DataView over the
    /// query's table. <see cref="DataViewTextOrder"/> compares names the way that DataView did, and
    /// the sort is stable, as the DataView was: names it held equal keep the database's order.
    /// </summary>
    public sealed class OrderEntryChoices : IOrderEntryChoices
    {
        private readonly IActiveCustomers _customers;
        private readonly IProductsForSale _products;
        private readonly ISiteCulture _culture;

        public OrderEntryChoices(IActiveCustomers customers, IProductsForSale products, ISiteCulture culture)
        {
            _customers = customers;
            _products = products;
            _culture = culture;
        }

        public IList<Customer> Customers()
        {
            return _customers.All().OrderBy(c => c.Name, new DataViewTextOrder(_culture.Culture)).ToList();
        }

        public IList<Product> Products()
        {
            return _products.All();
        }

        public IList<string> ShipStates()
        {
            return ShipToStates.All;
        }
    }
}

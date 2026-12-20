using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using Acme.OrderDesk.Business;
using Acme.OrderDesk.Business.Tests.Fakes;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    /// <summary>ENTRY-1 to ENTRY-3.</summary>
    public class OrderEntryChoicesTests
    {
        private readonly ChoicesInMemory _store = new ChoicesInMemory();

        private IOrderEntryChoices Choices(string culture = "en-US")
        {
            return new OrderEntryChoices(_store, _store, new FixedCulture(culture));
        }

        private static string[] Names(IEnumerable<Customer> customers)
        {
            return customers.Select(c => c.Name).ToArray();
        }

        /// <summary>The names in the order a DataView sorts them, the way the page sorted them before.</summary>
        private static string[] AsADataViewSortsThem(string[] names, string culture)
        {
            // A table made while the culture is current takes it as its locale; this says so outright.
            var table = new DataTable { Locale = CultureInfo.GetCultureInfo(culture) };
            table.Columns.Add("Name", typeof(string));
            foreach (string name in names)
                table.Rows.Add(name);
            var view = new DataView(table) { Sort = "Name ASC" };
            return view.Cast<DataRowView>().Select(row => (string)row["Name"]).ToArray();
        }

        [Fact]
        public void The_customers_in_the_order_the_site_showed_them()
        {
            // The golden case "What a new order offers": the seeded customers come from the
            // database in id order and were shown in this order.
            Assert.Equal(
                new[] { "Baker & Sons Hardware", "Caf\u00e9 Royale Supply", "Kodiak Outfitters", "Oakridge Fasteners", "Oak-Ridge Tools", "O'Brien Builders", "St. Mary's School District" },
                Names(Choices().Customers()));
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("sv-SE")]
        public void The_customers_in_the_order_a_DataView_gives(string culture)
        {
            // Names that test the culture's rules: accents, case, width, punctuation, letters
            // that Swedish sorts after Z, and trailing spaces, which a DataView ignores.
            string[] names =
            {
                "zeta", "\u00c5ngstr\u00f6m AB", "Oak-Ridge", "oakridge", "O'Brien", "Obrien", "caf\u00e9", "Cafe", "CAFE ",
                "\uff21\uff23\uff2d\uff25", "acme", "\u00e4lv", "Zulu", "ab", "a b", "", "Ace\u3000",
            };
            _store.Customers = names.Select((name, i) => new Customer { Id = i + 1, Name = name }).ToList();

            Assert.Equal(AsADataViewSortsThem(names, culture), Names(Choices(culture).Customers()));
        }

        [Fact]
        public void Names_held_equal_keep_the_order_the_database_gave()
        {
            // "Cafe", "CAFE " and "cafe" are equal to a DataView: case and trailing spaces do not count.
            _store.Customers = new List<Customer>
            {
                new Customer { Id = 5, Name = "Cafe" },
                new Customer { Id = 2, Name = "Baker" },
                new Customer { Id = 9, Name = "CAFE " },
                new Customer { Id = 1, Name = "cafe" },
            };

            Assert.Equal(new[] { 2, 5, 9, 1 }, Choices().Customers().Select(c => c.Id).ToArray());
        }

        [Fact]
        public void The_products_as_the_store_gives_them()
        {
            IList<Product> products = Choices().Products();

            Assert.Equal(11, products.Count);
            Assert.Equal("CL-9001", products[0].Sku);
            Assert.Equal("TL-2003", products[10].Sku);
        }

        [Fact]
        public void The_ten_ship_to_states()
        {
            Assert.Equal(new[] { "AK", "AZ", "CA", "CO", "FL", "HI", "NY", "OR", "TX", "WA" }, Choices().ShipStates());
        }
    }
}

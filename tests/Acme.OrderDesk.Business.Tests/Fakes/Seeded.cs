using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>The customers and products the site seeds a new database with, as tests/golden/catalog.json recorded them.</summary>
    internal static class Seeded
    {
        public static List<Customer> Customers()
        {
            return new List<Customer>
            {
                new Customer { Id = 1, Name = "Baker & Sons Hardware", Email = "orders@bakerandsons.example", Tier = "GOLD", State = "TX", TaxExempt = false, CreditLimit = 10000m },
                new Customer { Id = 2, Name = "Caf\u00e9 Royale Supply", Email = "purchasing@caferoyale.example", Tier = "SILVER", State = "CA", TaxExempt = false, CreditLimit = 5000m },
                new Customer { Id = 3, Name = "Oak-Ridge Tools", Email = "ap@oak-ridge-tools.example", Tier = "BRONZE", State = "NY", TaxExempt = false, CreditLimit = 2500m },
                new Customer { Id = 4, Name = "Oakridge Fasteners", Email = "office@oakridgefasteners.example", Tier = "BRONZE", State = "FL", TaxExempt = false, CreditLimit = 3000m },
                new Customer { Id = 5, Name = "St. Mary's School District", Email = "facilities@stmarys-isd.example", Tier = "SILVER", State = "TX", TaxExempt = true, CreditLimit = 20000m },
                new Customer { Id = 6, Name = "Kodiak Outfitters", Email = "gear@kodiak-outfitters.example", Tier = "GOLD", State = "AK", TaxExempt = false, CreditLimit = 8000m },
                new Customer { Id = 7, Name = "O'Brien Builders", Email = "sean@obrienbuilders.example", Tier = "BRONZE", State = "OR", TaxExempt = false, CreditLimit = 1500m },
            };
        }

        /// <summary>
        /// The open balances of the seeded customers: the totals of their orders that are new, on
        /// hold or approved. Customer 1's orders shipped and customer 5's was cancelled.
        /// </summary>
        public static Dictionary<int, decimal> OpenBalances()
        {
            return new Dictionary<int, decimal> { { 1, 0m }, { 2, 511.82m }, { 3, 280.83m }, { 4, 0m }, { 5, 0m }, { 6, 0m }, { 7, 1610.10m } };
        }

        /// <summary>How many orders each seeded customer has that were not cancelled.</summary>
        public static Dictionary<int, int> OrdersNotCancelled()
        {
            return new Dictionary<int, int> { { 1, 2 }, { 2, 1 }, { 3, 1 }, { 4, 0 }, { 5, 0 }, { 6, 0 }, { 7, 2 } };
        }

        public static List<Product> Products()
        {
            return new List<Product>
            {
                new Product { Id = 1, Sku = "HW-1001", Name = "Hex Bolt 1/2 in (box of 100)", Category = "HARDWARE", UnitPrice = 12.5m, WeightLbs = 4.2, UnitsInStock = 500 },
                new Product { Id = 2, Sku = "HW-1002", Name = "Deck Screw #8 (5 lb pail)", Category = "HARDWARE", UnitPrice = 24.99m, WeightLbs = 5, UnitsInStock = 320 },
                new Product { Id = 3, Sku = "TL-2001", Name = "Cordless Drill 18V", Category = "TOOLS", UnitPrice = 129m, WeightLbs = 6.5, UnitsInStock = 40 },
                new Product { Id = 4, Sku = "TL-2002", Name = "Framing Hammer 22 oz", Category = "TOOLS", UnitPrice = 34.95m, WeightLbs = 1.9, UnitsInStock = 150 },
                new Product { Id = 5, Sku = "SF-3001", Name = "Safety Glasses (12 pack)", Category = "SAFETY", UnitPrice = 18m, WeightLbs = 1.1, UnitsInStock = 400 },
                new Product { Id = 6, Sku = "SF-3002", Name = "Hard Hat Type II", Category = "SAFETY", UnitPrice = 27.5m, WeightLbs = 0.9, UnitsInStock = 75 },
                new Product { Id = 7, Sku = "HW-1003", Name = "Washer Assortment", Category = "HARDWARE", UnitPrice = 4.25m, WeightLbs = 0.1, UnitsInStock = 900 },
                new Product { Id = 8, Sku = "HW-1004", Name = "Concrete Mix 80 lb", Category = "HARDWARE", UnitPrice = 6.75m, WeightLbs = 80, UnitsInStock = 120 },
                new Product { Id = 9, Sku = "TL-2003", Name = "Laser Level", Category = "TOOLS", UnitPrice = 249.99m, WeightLbs = 3.3, UnitsInStock = 6 },
                new Product { Id = 10, Sku = "CL-9001", Name = "Paint Tray Set (clearance)", Category = "CLEARANCE", UnitPrice = 3.33m, WeightLbs = 0.7, UnitsInStock = 60 },
                new Product { Id = 11, Sku = "CL-9002", Name = "Work Gloves, last season (clearance)", Category = "CLEARANCE", UnitPrice = 5m, WeightLbs = 0.4, UnitsInStock = 8 },
                new Product { Id = 12, Sku = "TL-1999", Name = "Corded Drill (discontinued)", Category = "TOOLS", UnitPrice = 59m, WeightLbs = 5.5, UnitsInStock = 0 },
            };
        }
    }
}

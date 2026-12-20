using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>The customers and products the site seeds a new database with, as tests/golden/catalog.json recorded them.</summary>
    internal static class Seeded
    {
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

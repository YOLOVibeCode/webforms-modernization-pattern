-- Demo data. Order dates are relative to the day the database is created,
-- so the dashboard and the order list always have something current to show.

INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Baker & Sons Hardware', 'orders@bakerandsons.example', 'GOLD', 'TX', 0, 10000, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Café Royale Supply', 'purchasing@caferoyale.example', 'SILVER', 'CA', 0, 5000, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Oak-Ridge Tools', 'ap@oak-ridge-tools.example', 'BRONZE', 'NY', 0, 2500, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Oakridge Fasteners', 'office@oakridgefasteners.example', 'BRONZE', 'FL', 0, 3000, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('St. Mary''s School District', 'facilities@stmarys-isd.example', 'SILVER', 'TX', 1, 20000, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Kodiak Outfitters', 'gear@kodiak-outfitters.example', 'GOLD', 'AK', 0, 8000, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('O''Brien Builders', 'sean@obrienbuilders.example', 'BRONZE', 'OR', 0, 1500, 1);
INSERT INTO Customers (Name, Email, Tier, State, TaxExempt, CreditLimit, IsActive) VALUES ('Zenith Lumber (closed account)', 'nobody@zenith-lumber.example', 'BRONZE', 'WA', 0, 0, 0);

INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('HW-1001', 'Hex Bolt 1/2 in (box of 100)', 'HARDWARE', 12.50, 4.2, 500, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('HW-1002', 'Deck Screw #8 (5 lb pail)', 'HARDWARE', 24.99, 5.0, 320, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('TL-2001', 'Cordless Drill 18V', 'TOOLS', 129.00, 6.5, 40, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('TL-2002', 'Framing Hammer 22 oz', 'TOOLS', 34.95, 1.9, 150, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('SF-3001', 'Safety Glasses (12 pack)', 'SAFETY', 18.00, 1.1, 400, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('SF-3002', 'Hard Hat Type II', 'SAFETY', 27.50, 0.9, 75, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('HW-1003', 'Washer Assortment', 'HARDWARE', 4.25, 0.1, 900, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('HW-1004', 'Concrete Mix 80 lb', 'HARDWARE', 6.75, 80.0, 120, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('TL-2003', 'Laser Level', 'TOOLS', 249.99, 3.3, 6, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('CL-9001', 'Paint Tray Set (clearance)', 'CLEARANCE', 3.33, 0.7, 60, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('CL-9002', 'Work Gloves, last season (clearance)', 'CLEARANCE', 5.00, 0.4, 8, 0);
INSERT INTO Products (Sku, Name, Category, UnitPrice, WeightLbs, UnitsInStock, Discontinued) VALUES ('TL-1999', 'Corded Drill (discontinued)', 'TOOLS', 59.00, 5.5, 0, 1);

INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-40 days') || '-0001', 1, datetime('now', 'localtime', '-40 days'), 'SHIPPED', 'TX', NULL, 0, 516.00, 36.12, 29.95, 42.06, 551.89, NULL, 'Clerk', datetime('now', 'localtime', '-38 days'), 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-30 days') || '-0002', 5, datetime('now', 'localtime', '-30 days'), 'CANCELLED', 'TX', NULL, 0, 1530.00, 45.90, 0, 0, 1484.10, 'Cancelled by the district: budget freeze.', NULL, NULL, 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-21 days') || '-0003', 1, datetime('now', 'localtime', '-21 days'), 'SHIPPED', 'TX', NULL, 0, 237.50, 16.63, 36.25, 21.21, 278.33, NULL, 'Manager', datetime('now', 'localtime', '-19 days'), 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-9 days') || '-0004', 7, datetime('now', 'localtime', '-9 days'), 'APPROVED', 'OR', NULL, 0, 313.50, 0, 14.95, 0, 328.45, NULL, 'Clerk', NULL, 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-6 days') || '-0005', 3, datetime('now', 'localtime', '-6 days'), 'NEW', 'NY', NULL, 0, 249.99, 0, 7.95, 22.89, 280.83, 'Leave at loading dock B.' || char(13) || char(10) || 'Call Dana before delivery.', NULL, NULL, 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-2 days') || '-0006', 2, datetime('now', 'localtime', '-2 days'), 'APPROVED', 'CA', NULL, 0, 463.20, 13.90, 29.95, 32.57, 511.82, NULL, 'Clerk', NULL, 0);
INSERT INTO Orders (OrderNumber, CustomerId, OrderDate, Status, ShipState, PromoCode, Rush, Merchandise, Discount, Shipping, Tax, Total, Notes, ApprovedBy, ShippedDate, CancelFee)
VALUES ('SO-' || strftime('%Y%m', 'now', 'localtime', '-1 days') || '-0007', 7, datetime('now', 'localtime', '-1 days'), 'HOLD', 'OR', NULL, 0, 1281.65, 0, 0, 0, 1281.65, 'Second order this month. Check with credit.', NULL, NULL, 0);

INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (1, 3, 4, 129.00, 0, 516.00);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (2, 5, 100, 18.00, 15, 1530.00);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (3, 1, 20, 12.50, 5, 237.50);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (4, 6, 12, 27.50, 5, 313.50);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (5, 9, 1, 249.99, 0, 249.99);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (6, 3, 2, 129.00, 0, 258.00);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (6, 5, 12, 18.00, 5, 205.20);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (7, 4, 10, 34.95, 5, 332.03);
INSERT INTO OrderLines (OrderId, ProductId, Quantity, UnitPrice, DiscountPct, LineTotal) VALUES (7, 2, 40, 24.99, 5, 949.62);

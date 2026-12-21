-- Acme OrderDesk schema. Money is REAL, dates are 'yyyy-MM-dd HH:mm:ss' text in local time.

CREATE TABLE Customers (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Name        TEXT    NOT NULL,
    Email       TEXT    NOT NULL,
    Tier        TEXT    NOT NULL,              -- GOLD, SILVER, BRONZE
    State       TEXT    NOT NULL,
    TaxExempt   INTEGER NOT NULL DEFAULT 0,
    CreditLimit REAL    NOT NULL,
    IsActive    INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE Products (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    Sku          TEXT    NOT NULL,
    Name         TEXT    NOT NULL,
    Category     TEXT    NOT NULL,             -- HARDWARE, TOOLS, SAFETY, CLEARANCE
    UnitPrice    REAL    NOT NULL,
    WeightLbs    REAL    NOT NULL,
    UnitsInStock INTEGER NOT NULL,
    Discontinued INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE Orders (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderNumber TEXT    NOT NULL,
    CustomerId  INTEGER NOT NULL,
    OrderDate   TEXT    NOT NULL,
    Status      TEXT    NOT NULL,              -- NEW, HOLD, APPROVED, SHIPPED, CANCELLED
    ShipState   TEXT    NOT NULL,
    PromoCode   TEXT,
    Rush        INTEGER NOT NULL DEFAULT 0,
    Merchandise REAL    NOT NULL,
    Discount    REAL    NOT NULL,
    Shipping    REAL    NOT NULL,
    Tax         REAL    NOT NULL,
    Total       REAL    NOT NULL,
    Notes       TEXT,
    ApprovedBy  TEXT,
    ShippedDate TEXT,
    CancelFee   REAL    NOT NULL DEFAULT 0
);

CREATE TABLE OrderLines (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId     INTEGER NOT NULL,
    ProductId   INTEGER NOT NULL,
    Quantity    INTEGER NOT NULL,
    UnitPrice   REAL    NOT NULL,
    DiscountPct REAL    NOT NULL,
    LineTotal   REAL    NOT NULL
);

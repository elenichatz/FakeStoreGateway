CREATE TABLE IF NOT EXISTS Products (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VendorProductId INTEGER NOT NULL,
    Title TEXT NOT NULL,
    Price NUMERIC(18,2) NOT NULL,
    Description TEXT NOT NULL,
    Category TEXT NOT NULL,
    Image TEXT NOT NULL,
    CreatedAtUtc TEXT NOT NULL,
    LastSyncedAtUtc TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_Products_VendorProductId
ON Products (VendorProductId);

CREATE TABLE IF NOT EXISTS Accounts (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VendorUserId INTEGER NOT NULL,
    Email TEXT NOT NULL,
    FirstName TEXT NOT NULL,
    LastName TEXT NOT NULL,
    CreatedAtUtc TEXT NOT NULL,
    UpdatedAtUtc TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_Accounts_VendorUserId
ON Accounts (VendorUserId);

CREATE UNIQUE INDEX IF NOT EXISTS IX_Accounts_Email
ON Accounts (Email);

CREATE TABLE IF NOT EXISTS Orders (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId INTEGER NOT NULL,
    VendorOrderId INTEGER NULL,
    IdempotencyKey TEXT NOT NULL,
    RequestPayloadHash TEXT NOT NULL DEFAULT '',
    Status INTEGER NOT NULL,
    SubtotalAmount NUMERIC(18,2) NOT NULL,
    DiscountAmount NUMERIC(18,2) NOT NULL,
    TotalAmount NUMERIC(18,2) NOT NULL,
    CreatedAtUtc TEXT NOT NULL,
    UpdatedAtUtc TEXT NOT NULL,
    SubmittedAtUtc TEXT NULL,
    FOREIGN KEY (AccountId) REFERENCES Accounts(Id) ON DELETE CASCADE,
    CONSTRAINT CK_Orders_SubtotalAmount_NonNegative CHECK (SubtotalAmount >= 0),
    CONSTRAINT CK_Orders_DiscountAmount_NonNegative CHECK (DiscountAmount >= 0),
    CONSTRAINT CK_Orders_TotalAmount_NonNegative CHECK (TotalAmount >= 0),
    CONSTRAINT CK_Orders_DiscountAmount_Le_Subtotal CHECK (DiscountAmount <= SubtotalAmount)
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_Orders_AccountId_IdempotencyKey
ON Orders (AccountId, IdempotencyKey);

CREATE TABLE IF NOT EXISTS OrderItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId INTEGER NOT NULL,
    ProductId INTEGER NOT NULL,
    Quantity INTEGER NOT NULL,
    UnitPrice NUMERIC(18,2) NOT NULL,
    LineTotal NUMERIC(18,2) NOT NULL,
    FOREIGN KEY (OrderId) REFERENCES Orders(Id) ON DELETE CASCADE,
    FOREIGN KEY (ProductId) REFERENCES Products(Id) ON DELETE RESTRICT,
    CONSTRAINT CK_OrderItems_Quantity_Positive CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPrice_NonNegative CHECK (UnitPrice >= 0),
    CONSTRAINT CK_OrderItems_LineTotal_NonNegative CHECK (LineTotal >= 0)
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_OrderItems_OrderId_ProductId
ON OrderItems (OrderId, ProductId);

CREATE TABLE IF NOT EXISTS BackgroundOperations (
    Id TEXT PRIMARY KEY,
    Type TEXT NOT NULL,
    PayloadJson TEXT NOT NULL,
    Status INTEGER NOT NULL,
    SubmittedAtUtc TEXT NOT NULL,
    StartedAtUtc TEXT NULL,
    CompletedAtUtc TEXT NULL,
    Message TEXT NULL,
    ResourceId TEXT NULL,
    Error TEXT NULL,
    AttemptCount INTEGER NOT NULL,
    NextAttemptAtUtc TEXT NULL
);

CREATE INDEX IF NOT EXISTS IX_BackgroundOperations_Status_SubmittedAtUtc
ON BackgroundOperations (Status, NextAttemptAtUtc, SubmittedAtUtc);

CREATE TABLE IF NOT EXISTS "Products" (
    "Id" INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    "VendorProductId" INTEGER NOT NULL,
    "Title" VARCHAR(500) NOT NULL,
    "Price" NUMERIC(18,2) NOT NULL,
    "Description" VARCHAR(2000) NOT NULL,
    "Category" VARCHAR(255) NOT NULL,
    "Image" VARCHAR(2048) NOT NULL,
    "CreatedAtUtc" TIMESTAMPTZ NOT NULL,
    "LastSyncedAtUtc" TIMESTAMPTZ NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Products_VendorProductId"
ON "Products" ("VendorProductId");

CREATE TABLE IF NOT EXISTS "Accounts" (
    "Id" INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    "VendorUserId" INTEGER NOT NULL,
    "Email" VARCHAR(320) NOT NULL,
    "FirstName" VARCHAR(255) NOT NULL,
    "LastName" VARCHAR(255) NOT NULL,
    "CreatedAtUtc" TIMESTAMPTZ NOT NULL,
    "UpdatedAtUtc" TIMESTAMPTZ NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Accounts_VendorUserId"
ON "Accounts" ("VendorUserId");

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Accounts_Email"
ON "Accounts" ("Email");

CREATE TABLE IF NOT EXISTS "Orders" (
    "Id" INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    "AccountId" INTEGER NOT NULL,
    "VendorOrderId" INTEGER NULL,
    "IdempotencyKey" VARCHAR(100) NOT NULL,
    "RequestPayloadHash" VARCHAR(128) NOT NULL DEFAULT '',
    "Status" INTEGER NOT NULL,
    "SubtotalAmount" NUMERIC(18,2) NOT NULL,
    "DiscountAmount" NUMERIC(18,2) NOT NULL,
    "TotalAmount" NUMERIC(18,2) NOT NULL,
    "CreatedAtUtc" TIMESTAMPTZ NOT NULL,
    "UpdatedAtUtc" TIMESTAMPTZ NOT NULL,
    "SubmittedAtUtc" TIMESTAMPTZ NULL,
    CONSTRAINT "FK_Orders_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts"("Id") ON DELETE CASCADE,
    CONSTRAINT "CK_Orders_SubtotalAmount_NonNegative" CHECK ("SubtotalAmount" >= 0),
    CONSTRAINT "CK_Orders_DiscountAmount_NonNegative" CHECK ("DiscountAmount" >= 0),
    CONSTRAINT "CK_Orders_TotalAmount_NonNegative" CHECK ("TotalAmount" >= 0),
    CONSTRAINT "CK_Orders_DiscountAmount_Le_Subtotal" CHECK ("DiscountAmount" <= "SubtotalAmount")
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Orders_AccountId_IdempotencyKey"
ON "Orders" ("AccountId", "IdempotencyKey");

CREATE TABLE IF NOT EXISTS "OrderItems" (
    "Id" INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    "OrderId" INTEGER NOT NULL,
    "ProductId" INTEGER NOT NULL,
    "Quantity" INTEGER NOT NULL,
    "UnitPrice" NUMERIC(18,2) NOT NULL,
    "LineTotal" NUMERIC(18,2) NOT NULL,
    CONSTRAINT "FK_OrderItems_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_OrderItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products"("Id") ON DELETE RESTRICT,
    CONSTRAINT "CK_OrderItems_Quantity_Positive" CHECK ("Quantity" > 0),
    CONSTRAINT "CK_OrderItems_UnitPrice_NonNegative" CHECK ("UnitPrice" >= 0),
    CONSTRAINT "CK_OrderItems_LineTotal_NonNegative" CHECK ("LineTotal" >= 0)
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_OrderItems_OrderId_ProductId"
ON "OrderItems" ("OrderId", "ProductId");

CREATE TABLE IF NOT EXISTS "BackgroundOperations" (
    "Id" UUID PRIMARY KEY,
    "Type" VARCHAR(100) NOT NULL,
    "PayloadJson" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "SubmittedAtUtc" TIMESTAMPTZ NOT NULL,
    "StartedAtUtc" TIMESTAMPTZ NULL,
    "CompletedAtUtc" TIMESTAMPTZ NULL,
    "Message" TEXT NULL,
    "ResourceId" TEXT NULL,
    "Error" TEXT NULL,
    "AttemptCount" INTEGER NOT NULL,
    "NextAttemptAtUtc" TIMESTAMPTZ NULL
);

CREATE INDEX IF NOT EXISTS "IX_BackgroundOperations_Status_SubmittedAtUtc"
ON "BackgroundOperations" ("Status", "NextAttemptAtUtc", "SubmittedAtUtc");

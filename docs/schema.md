# Data Structure

```mermaid
erDiagram
    Products {
        int Id PK
        int VendorProductId UK
        string Title
        decimal Price
        string Description
        string Category
        string Image
        datetime CreatedAtUtc
        datetime LastSyncedAtUtc
    }

    Accounts {
        int Id PK
        int VendorUserId UK
        string Email UK
        string FirstName
        string LastName
        datetime CreatedAtUtc
        datetime UpdatedAtUtc
    }
```

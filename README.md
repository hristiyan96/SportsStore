# SportsStore

SportsStore is the system for a sports shop in Sofia. Shoppers browse footwear, team kit, and equipment that is actually in stock, keep a cart, and place a delivery order. Staff run the stock room and the orders from an administration area. Disclaimer:Parts of this project were developed with assistance from Cursor's AI agent, specifically the overall design of the website.I reviewed, tested, and understand all code."

## What the shop does

- The catalog searches by name, brand, SKU, or description, filters by category, and pages six products at a time. Search, the category list, and the pager update the product list without reloading the rest of the page. The same address still works when JavaScript is off.
- A product page shows the brand, price, description, and live stock, and accepts one review from a signed-in customer.
- The cart lives in the session. Adding, changing a quantity, or removing a line checks the current stock.
- Checkout takes a name, phone, address, and city. Guests can order. A signed-in customer's order is stored against that account. Placing the order reduces stock in one transaction; if a later line does not have enough stock, nothing is saved.
- Registration creates a User. The administration area is limited to the Administrator role: a dashboard, product create/edit/deactivate, category and brand management, and order status (Pending, Paid, Packed, Shipped, Completed, Cancelled). Deactivated products stay in the database and leave the public catalog.

## Architecture

The solution keeps the web interface, the business rules, and the database apart:

| Project | Responsibility |
| --- | --- |
| `src/SportsStore.Web` | ASP.NET Core MVC: storefront, cart, checkout, accounts, and the Admin area |
| `src/SportsStore.Services` | Catalog, cart, orders, reviews, and administration rules |
| `src/SportsStore.Data` | Entity Framework Core, SQL Server, migrations, and seed data |
| `src/SportsStore.Core` | Entities shared by the other projects |
| `tests/SportsStore.Tests` | xUnit tests for the catalog, cart, orders, reviews, and administration services |

Controllers call services. Services use `ApplicationDbContext`. Views do not query the database.

## Setup

- .NET 8 SDK
- SQL Server LocalDB, which ships with Visual Studio and with SQL Server Express LocalDB

The connection string is `DefaultConnection` in `src/SportsStore.Web/appsettings.json`. It points at LocalDB database `SportsStoreDb`.

```bash
dotnet run --project src/SportsStore.Web
```

The http profile listens on `http://localhost:5082`. In Development the app applies pending migrations on startup.

```bash
dotnet test SportsStore.sln
```

## Seeding

The opening catalog is data in the first migration, so it is inserted when that migration runs:

- 4 categories: Footwear, Team kit, Equipment, Accessories
- 4 brands: Nike, Adidas, Wilson, Select
- 2 suppliers
- 12 active products

In Development only, startup also creates the User and Administrator roles and one administrator if that account does not exist yet:

- Email: `admin@sportsstore.local`
- Password: `Admin123!`

That password is for the local database. Registration from the site creates a User account. A new password must be at least 6 characters and include an uppercase letter, a lowercase letter, a digit, and a symbol. Email addresses are unique.

## Tests

`dotnet test` runs 30 tests:

- Catalog search, inactive products and categories, and paging use the EF Core in-memory provider.
- Cart add, quantity, stock limits, and remove use the same provider.
- Checkout uses SQLite, because placing an order depends on a transaction and a conditional stock update. The tests cover a valid order, a short line that rolls stock back, a product that is no longer for sale, and a card payment recorded once.
- Reviews cover the rating and length limits, a product that is not for sale, and one review per customer.
- Administration covers category and brand changes, product create and deactivate, order status, and the dashboard counts.

## Security

- The Admin area requires the Administrator role. Other visitors are sent to the login or access-denied page.
- Publishing a review requires a signed-in user, and each user can review a product once.
- Every unsafe request expects an antiforgery token. Razor encodes product and review text on the way out.
- The cart cookie is HttpOnly. Passwords are stored as ASP.NET Core Identity hashes.
- Outside Development the app uses HSTS. Unhandled errors and unknown addresses use the shop's error and not-found pages instead of a framework screen.
- Stock is reduced only when the database still has at least the requested quantity, so two checkouts cannot sell the same last item.

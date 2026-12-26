# AldinAldinAPI

The backend of the AldinAldin marketplace: several sellers sell from a single shared catalog. The web app ([AldinAldinUI](https://github.com/mertcanatalay/AldinAldinUI)) and the mobile app ([AldinAldinMobile](https://github.com/mertcanatalay/AldinAldinMobile)) both use this API.

## Technologies

| | |
| --- | --- |
| Platform | .NET 10, ASP.NET Core Web API |
| Database | PostgreSQL + EF Core 10 (Npgsql), code-first migrations |
| Identity | ASP.NET Identity, JWT + refresh token, roles: `Buyer`, `Seller` (`Admin` is defined but has no panel) |
| Application | MediatR (CQRS), FluentValidation |
| Cart | Redis (StackExchange.Redis) |
| Real-time | SignalR (`/hubs/app`): new orders, status changes, notifications |
| Files | Cloudinary or SFTP (`Storage:Provider`) |
| Mail | MailKit SMTP or log only (`Mail:Provider`) |
| Logging | Serilog (+ Seq) |
| Documentation | Swagger / OpenAPI |

## Getting started

Requirements: .NET 10 SDK, PostgreSQL (5432), Redis (6379). Locally they can run in docker.

```bash
# 1) Personal settings: copy the sample and fill it in (this file is in .gitignore)
cp Presentation/AldinAldinAPI.Api/appsettings.Local.example.json Presentation/AldinAldinAPI.Api/appsettings.Local.json

# 2) Database schema
dotnet ef database update -p Infrastructure/AldinAldinAPI.Persistence -s Presentation/AldinAldinAPI.Api

# 3) Run
dotnet run --project Presentation/AldinAldinAPI.Api     # http://localhost:5084  (Swagger: /swagger)
```

Settings in `appsettings.Local.json`:

| Key | Description |
| --- | --- |
| `Token:SecurityKey` | JWT signing key |
| `Cloudinary:*` | Photo uploads (for `Storage:Provider = Cloudinary`) |
| `Mail:*` | Default is `Provider: Log`: mails are only written to the log. For real sending use `Smtp` + Host/Port/Username/Password (the sample has a Gmail example) |
| `Sftp:Password` | For `Storage:Provider = Sftp` |

In `appsettings.json`: `ConnectionStrings:PostgreSQL`, `Redis`, the `Cors:Origins` / `Client:Url` of the web app (default `http://localhost:5173`).

## Layers

```
Core/
  AldinAldinAPI.Domain          Entities (Product, Listing, Order, Shipment, Store…), enums, role constants
  AldinAldinAPI.Application     Business rules: Features, DTOs, Mapping, Behaviors, interfaces (repository, services)
Infrastructure/
  AldinAldinAPI.Persistence     DbContext, EF configurations, migrations, repositories
  AldinAldinAPI.Infrastructure  JWT, mail, file storage
  AldinAldinAPI.Redis           Cart store (ICartStore)
  AldinAldinAPI.SignalR         Hub + IRealtimeNotifier
Presentation/
  AldinAldinAPI.Api             Controllers, middlewares (exceptions, log context), Program.cs
```

Dependencies point inward: Application only knows interfaces such as `ICartStore` and `IFileStorage`, and Infrastructure provides the implementations.

### Features layout

Each operation lives in its own file, and the namespace matches the folder:

```
Application/Features/Orders/
  Commands/    CreateOrder.cs, CancelOrder.cs, UpdateOrderStatus.cs      (change data: command + handler)
  Queries/     GetMyOrders.cs, GetOrderByNo.cs, GetSellerOrdersPage.cs   (read data: query + handler)
  Validators/  CreateOrderValidator.cs, …
```

- Helpers shared by several operations sit in the feature root: `Products/CatalogFilters.cs`, `Cart/CartService.cs`, `Seller/SellerPaging.cs`, …
- `DTOs/`: one file per DTO.
- `Mapping/`: `x.ToDto()` conversions, one file per entity (`partial class Mappings`).

### Request flow

`Controller → MediatR → LoggingBehavior → ValidationBehavior (FluentValidation, 400 + Turkish messages on error) → Handler → Repository/EF → ToDto()`

Errors are turned into a `{ message, errors }` JSON response by `ExceptionMiddleware`.

Adding a new endpoint: write the query/command + handler (and a validator if needed) under `Features/<Topic>/Queries|Commands/`, then call `mediator.Send(...)` from the controller. Handlers and validators are found automatically from the assembly.

## Key business rules

- **Multi-seller catalog**
  - `Product` is the catalog product. `Listing` is one store's offer for that product (price, stock, SKU, shipping).
  - Several stores can sell the same product.
  - Featured offer order: in stock → cheapest → ships today → highest store rating.
  - Only the seller who created the product can change its catalog details (`CanEditCatalog`). The others manage only their own offer.
  - When adding a product, the seller first searches the catalog (by barcode too). If the product exists, the seller only makes an offer.
- **Orders**
  - For an order with several sellers, a separate `Shipment` (parcel) is created per seller.
  - Each seller ships their own parcel and enters the carrier and tracking number.
  - The buyer sees all parcels, a seller sees only their own.
- **Returns**: the buyer opens a request for a delivered item. The seller approves or rejects it, and an approved return is refunded.
- **Reviews**: only a buyer who bought and received the product can review it. The seller can reply.
- **Favorites**: stored per product and per user (the `Favorites` table). The guest favorites the client sends are merged on login (`POST /favorites/merge`).
- **Cart**: in Redis (30 days). The guest cart is merged into the account on login.
- **Soft delete**: deleted records stay in the database with a flag and are left out by global query filters.

## Pagination

All lists return `PagedResult<T>(Items, Total, Page, PageSize, Counts?, Average?)`. `Counts` holds the tab counts (e.g. `"Kargoda": 2`), `Average` the average rating.

Parameters: `?page=1&pageSize=20`. Each list caps the maximum page size: catalog 60, seller lists 100.

Handler pattern:
1. Count.
2. Fetch only the Ids of the current page (from the sorted query).
3. Load the details by those Ids with `WithDetails()`.

This avoids `Skip/Take` on an `Include` query.

| Endpoint | Note |
| --- | --- |
| `GET /products` | Catalog: category, subcategory, brand, price, search, sort |
| `GET /products/facets` | Filter counts |
| `GET /products/{id}/reviews` | `rating` filter, average |
| `GET /stores/{id}/products` | Store page |
| `GET /orders/me`, `GET /returns/me`, `GET /favorites` | Buyer lists (`GET /favorites/ids`: heart icons only) |
| `GET /seller/orders \| products \| reviews \| returns \| notifications` | Seller panel, `GET /seller/summary`: menu badge counts |

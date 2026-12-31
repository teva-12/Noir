# RΛZZMN store API

.NET 10 backend for the RΛZZMN storefront in `/dist`. It follows the same layers as EasyShop
(Domain, Application, Infrastructure, API) and serves the storefront itself, so the page and the API share one origin.

| Part | What it does |
| --- | --- |
| `GET /api/products` | Live prices and stock. The storefront uses them when the API answers. |
| `POST /api/orders` | Guest checkout. Validates the details, recomputes prices and the Duo discount, takes stock and returns an order number (`RZ-XXXXXXXXXX`). |
| `/admin/` | Admin page: orders (change status, cancel restores stock), prices and stock. |
| `/api/admin/*` | JSON API behind the admin page (cookie sign-in, rate limit, 5-failure lockout, CSRF header). |

If the API is unreachable, the storefront falls back to its built-in catalog and sends the order to WhatsApp exactly as before.

## Run locally

1. Open `backend/Noir.slnx` in Visual Studio.
2. Set the admin account (right-click `Noir.Api`, Manage User Secrets):

```json
{
  "Admin": { "Email": "you@example.com", "Password": "at least 12 characters" }
}
```

3. Create the first migration (Package Manager Console, Default project `Noir.Infrastructure`, Startup project `Noir.Api`):

```
Add-Migration InitialCreate
```

4. Press F5. The database is created, the nine designs are seeded and the storefront opens at `https://localhost:7210/`. The admin page is at `/admin/`.

## Deploy (MonsterASP)

1. Create `appsettings.Production.json` next to the published files (never commit it):

```json
{
  "ConnectionStrings": { "Default": "<your host connection string>" },
  "Admin": { "Email": "you@example.com", "Password": "at least 12 characters" }
}
```

2. Publish `Noir.Api` (Release). The publish copies `/dist` into `wwwroot`, so rebuild the storefront first with `node build92.cjs`.
3. Restart the site. The first start applies the migration and seeds the catalog.
4. Remove `Admin:Password` from the production file once the admin account exists.

## Notes

- Stock numbers in the seed are placeholders (25 each, Style 18 at 0). Set the real ones in `/admin/`.
- Order stock is taken with one conditional `UPDATE`, so two customers cannot buy the last piece.
- A customer who goes back and corrects their details reuses the same order (same `requestId`) instead of creating a second one.

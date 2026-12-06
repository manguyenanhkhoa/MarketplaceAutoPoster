# Marketplace Auto Poster V2

V1 is a Windows WPF desktop application. V2 introduces a separate ASP.NET Core Web API so listings and scheduled-post records can be managed from a phone or laptop.

## Projects

- `src/MarketplaceAutoPoster`: existing WPF app (preserved).
- `src/MarketplaceAutoPoster.Web`: ASP.NET Core Web API.
- Both projects use the same SQLite database file when configured to the same data directory. On Windows, the default is `%LOCALAPPDATA%\\MarketplaceAutoPoster\\marketplace.db`. On Linux/VPS, set `MPA_DATA_DIR` to a persistent writable directory.

## Run Web API

```powershell
dotnet restore
dotnet run --project .\\src\\MarketplaceAutoPoster.Web\\MarketplaceAutoPoster.Web.csproj
```

Open Swagger at the URL printed by ASP.NET Core, usually `/swagger` in Development.

## V2 API

- `GET /api/listings`
- `GET /api/listings/{id}`
- `POST /api/listings`
- `PUT /api/listings/{id}`
- `DELETE /api/listings/{id}`
- `GET /api/schedules`
- `POST /api/schedules`
- `PUT /api/schedules/{id}/cancel`

A schedule is a persisted queue record only. It does not submit a listing to Facebook. A future worker must enforce Facebook's rules and require manual user review/confirmation. Do not automate around CAPTCHA, identity checks, rate limits, or platform safeguards.

## Security note

This initial API is intended for local development. Do not expose it directly to the public internet until authentication, authorization, HTTPS, rate limiting, and secure secret/configuration management are added. Protect the SQLite database, listing images, and browser profile as private data.

# Marketplace Auto Poster V2

V1 is a Windows WPF desktop application. V2 adds an ASP.NET Core Web API and a responsive browser dashboard that fits phone and laptop screens.

## Projects

- \`src/MarketplaceAutoPoster\`: existing Windows WPF app (preserved).
- \`src/MarketplaceAutoPoster.Web\`: ASP.NET Core Web API + responsive admin page in \`wwwroot/index.html\`.
- Both projects use the same SQLite schema. When running on the same Windows user account, they use \`%LOCALAPPDATA%\\MarketplaceAutoPoster\\marketplace.db\`. On Linux/VPS, set \`MPA_DATA_DIR\` to a persistent writable directory. The VPS database is server-side; a local desktop database is not automatically synced to it.

## Run the Web Admin locally

\`\`\`powershell
dotnet restore
dotnet run --project .\\src\\MarketplaceAutoPoster.Web\\MarketplaceAutoPoster.Web.csproj
\`\`\`

Open the local URL printed by ASP.NET Core (the launch profile uses \`http://localhost:5080\`). The dashboard is at \`/\`; Swagger is at \`/swagger\` in Development.

## V2 API

- \`GET /api/listings\`
- \`GET /api/listings/{id}\`
- \`POST /api/listings\`
- \`PUT /api/listings/{id}\`
- \`DELETE /api/listings/{id}\`
- \`GET /api/schedules\`
- \`POST /api/schedules\`
- \`PUT /api/schedules/{id}/cancel\`

A schedule is a persisted queue record only. No scheduler/worker is running yet and no listing is submitted to Facebook. A future worker must enforce Facebook's rules and require manual user review/confirmation. Do not automate around CAPTCHA, identity checks, rate limits, or platform safeguards.

## Important security limitation

The first dashboard/API increment has no login or authorization. Use it only on your own machine or a trusted private development network. Do not expose it to the public internet or deploy it to a VPS reachable by others until authentication, authorization, HTTPS, CSRF protection where applicable, rate limiting, and secure secret/configuration management are implemented. Protect the SQLite database, listing images, and browser profile as private data.

## Data directory

By default, the API stores \`marketplace.db\` in the current user's local application data directory. Configure \`MPA_DATA_DIR\` on the VPS to a persistent directory, for example \`/var/lib/marketplace-auto-poster\`.

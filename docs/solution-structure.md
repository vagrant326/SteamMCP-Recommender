# Solution Structure

This solution now keeps responsibilities separated by layer and by concern so new Steam features do not accumulate in a single file.

## Projects

- `SteamMCP.Domain`
  - Stable contracts, reason codes, response envelopes, and Steam-specific value parsing.
  - No HTTP, DI, or MCP host wiring.
- `SteamMCP.Application`
  - Request models, service interfaces, and input normalization/orchestration.
  - Decides what is valid to call, not how Steam is queried.
- `SteamMCP.Infrastructure.Steam`
  - Steam HTTP integration, store/community scraping, caching, throttling, and DTOs.
  - The `SteamWebApiClient` is a thin adapter over focused helper classes.
- `SteamMCP.Host.Stdio`
  - MCP server bootstrap and tool exposure only.

## Folder Conventions

### Domain

- `Constants/`
  - Shared tool names and reason-code vocabulary.
- `Contracts/`
  - Response envelope types shared across the solution.
- `Models/`
  - Steam-domain data grouped by area such as profile, library, and store.
- `Parsing/`
  - Steam identifier parsing and canonicalization helpers.

### Application

- `Contracts/`
  - Request records and service interfaces.
- `Services/`
  - Orchestration and validation before infrastructure calls.

### Infrastructure

- `Configuration/`
  - Runtime options.
- `DependencyInjection/`
  - Service registration only. `ISteamApiClient` is a deliberate singleton: the store throttle and catalog/tag caches live in it.
- `Clients/`
  - `SteamWebApiClient.cs`: `ISteamApiClient` adapter that delegates to focused collaborators.
  - `SteamProfileClient.cs`: profile, library, wishlist, and availability calls.
  - `SteamStoreClient.cs`: store search, metadata, and store-side caches.
  - `SteamTransport.cs`: HTTP request helpers, throttling, and URI building.
  - `SteamClientParsers.cs`: mapping and HTML parsing helpers.
  - `SteamTransportDtos.cs`: private transport DTOs.

## Adding A New Tool

1. Add or extend domain types only if the MCP contract needs new data.
2. Add the request shape and validation in `SteamMCP.Application`.
3. Implement the Steam call in the matching infrastructure client (`SteamProfileClient` or `SteamStoreClient`) and delegate to it from `SteamWebApiClient`.
4. Expose the tool from the stdio host after the lower layers are in place.

This keeps host code thin, application logic explicit, and infrastructure growth localized.
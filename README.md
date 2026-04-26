# NCache REST API

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com)

REST API wrappers for the **Alachisoft NCache SDK** — expose the full NCache feature set over HTTP so any language or platform can interact with your NCache cluster without needing the native SDK.

## Projects

| Project | SDK | Port | Description |
|---------|-----|------|-------------|
| `NCache.Enterprise.RestAPI` | `Alachisoft.NCache.SDK` | 5000 | Full Enterprise feature set (CRUD, Bulk, Tags, Groups, Admin) |
| `NCache.OpenSource.RestAPI` | `Alachisoft.NCache.OpenSource.SDK` | 5001 | Core feature set (CRUD, Bulk, Expiry, Admin) |
| `NCache.Common` | — | — | Shared DTOs and response models |

## Features

- **JWT authentication** — connect once, receive a bearer token; NCache connections are pooled server-side
- **Full CRUD** — Get, Add (strict), Insert (upsert), Remove, Contains, Get-and-Remove
- **Bulk operations** — GetBulk, AddBulk, InsertBulk, RemoveBulk in a single HTTP round-trip
- **Expiry** — Absolute and Sliding TTL per item
- **Enterprise-only** — Tags (get/remove by tag), Groups (get/remove by group/sub-group)
- **Administration** — Stats, Count, Key enumeration (paginated), Clear
- **Swagger UI** — interactive API documentation at `/swagger`
- **Landing page** — Bootstrap 5 page with tab-based client documentation (C#, Java, Python, JavaScript, PHP, Go, cURL)

## Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- A running NCache server (Enterprise or OpenSource)

### Configuration

Edit `appsettings.json` in either project and set a strong JWT secret:

```json
{
  "Jwt": {
    "Secret": "your-strong-secret-key-at-least-32-characters",
    "Issuer": "NCache.Enterprise.RestAPI",
    "Audience": "NCache.Enterprise.RestAPI.Clients"
  }
}
```

> **Security**: Never commit your real JWT secret. Use environment variables or a secrets manager in production.

### Run

```bash
# Enterprise
cd src/NCache.Enterprise.RestAPI
dotnet run

# OpenSource
cd src/NCache.OpenSource.RestAPI
dotnet run
```

### Connect

```bash
curl -X POST http://localhost:5000/api/auth/connect \
  -H "Content-Type: application/json" \
  -d '{"cacheName":"MyCache","serverAddress":"localhost","serverPort":9800}'
```

Save the returned `token` and include it as `Authorization: Bearer <token>` on all subsequent requests.

### Use the API

```bash
# Insert
curl -X PUT http://localhost:5000/api/cache \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"key":"user:1","value":{"name":"Alice"},"expiry":{"type":"Absolute","duration":"01:00:00"}}'

# Get
curl http://localhost:5000/api/cache/user:1 \
  -H "Authorization: Bearer $TOKEN"
```

## API Endpoints

### Authentication

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/connect` | Connect to NCache, receive JWT |
| DELETE | `/api/auth/disconnect` | Disconnect and invalidate token |
| GET | `/api/auth/status` | Current connection info |

### Cache Items

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/cache/{key}` | Get item |
| POST | `/api/cache` | Add item (409 if exists) |
| PUT | `/api/cache` | Insert / upsert item |
| DELETE | `/api/cache/{key}` | Remove item |
| HEAD | `/api/cache/{key}` | Contains (key exists check) |
| POST | `/api/cache/{key}/get-and-remove` | Atomic get + remove |

### Bulk Operations

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/cache/bulk/get` | Get multiple items |
| POST | `/api/cache/bulk/add` | Add multiple items |
| PUT | `/api/cache/bulk/insert` | Upsert multiple items |
| POST | `/api/cache/bulk/remove` | Remove multiple items |

### Administration

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/cache/admin/stats` | Cache statistics |
| GET | `/api/cache/admin/count` | Item count |
| GET | `/api/cache/admin/keys` | Paginated key list |
| POST | `/api/cache/admin/clear` | Clear all items |

### Tags (Enterprise only)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/cache/tags/keys` | Get keys by tag |
| POST | `/api/cache/tags/items` | Get items by tag |
| POST | `/api/cache/tags/remove` | Remove items by tag |

### Groups (Enterprise only)

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/cache/groups/items` | Get group data |
| POST | `/api/cache/groups/keys` | Get group keys |
| POST | `/api/cache/groups/remove` | Remove group |

## Security Considerations

- Change the `Jwt:Secret` in `appsettings.json` before running in any shared environment
- Use HTTPS in production (`UseHttpsRedirection` is in the pipeline)
- Token expiry defaults to 8 hours; adjust via `tokenExpiryHours` in the connect request
- The NCache server credentials are used only during connection — they are never stored in the JWT

## Client Documentation

Full code examples for C#, Java, Python, JavaScript, PHP, Go, and cURL are available:

- Interactively at the service's landing page (`http://localhost:5000/`)
- As Markdown files in each project's `docs/` folder

## License

MIT — see [LICENSE](LICENSE)

## Author

[zohaibpk](https://github.com/zohaibpk)

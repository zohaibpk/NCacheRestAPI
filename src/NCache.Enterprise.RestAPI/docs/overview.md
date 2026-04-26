# NCache Enterprise REST API — Overview

A REST API wrapper for the **Alachisoft NCache Enterprise SDK** that exposes the full NCache feature set over HTTP, making it accessible from any language or platform.

## Base URL

```
http://localhost:5000
```

## Authentication Flow

All endpoints (except `/api/auth/connect`) require a JWT bearer token.

### Step 1 — Connect

```http
POST /api/auth/connect
Content-Type: application/json

{
  "cacheName": "MyCache",
  "serverAddress": "192.168.1.100",
  "serverPort": 9800,
  "ncacheUsername": "optional",
  "ncachePassword": "optional",
  "tokenExpiryHours": 8
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGci...",
    "expiresAt": "2026-04-27T08:00:00Z",
    "cacheName": "MyCache",
    "serverAddress": "192.168.1.100",
    "serverPort": 9800
  }
}
```

### Step 2 — Use the Token

Include the token in every subsequent request:

```http
Authorization: Bearer eyJhbGci...
```

### Step 3 — Disconnect

```http
DELETE /api/auth/disconnect
Authorization: Bearer eyJhbGci...
```

## Response Envelope

All API responses share a common envelope:

```json
{
  "success": true,
  "data": { ... },
  "error": null
}
```

On failure:
```json
{
  "success": false,
  "data": null,
  "error": "Descriptive error message"
}
```

## Standard HTTP Status Codes

| Code | Meaning |
|------|---------|
| 200 | Success |
| 201 | Item created (Add) |
| 400 | Bad request / validation error |
| 401 | Missing or invalid token |
| 404 | Key not found |
| 409 | Key already exists (Add) |
| 503 | Cannot connect to NCache server |

## Expiry Options

Pass an `expiry` object on Add/Insert requests:

```json
{
  "expiry": {
    "type": "Absolute",
    "duration": "01:00:00"
  }
}
```

| Type | Behaviour |
|------|-----------|
| `None` | Item never expires |
| `Absolute` | Expires at a fixed point in time |
| `Sliding` | Expiry window resets on each access |

## Enterprise Features

The Enterprise API adds:

- **Tags** — tag items and retrieve/remove by tag
- **Groups / Sub-groups** — logical grouping of items
- **Get-and-Remove** — atomic read + delete

## API Reference

Visit [/swagger](/swagger) for the full interactive OpenAPI documentation.

## GitHub

[https://github.com/zohaibpk/ncache-rest-api](https://github.com/zohaibpk/ncache-rest-api)

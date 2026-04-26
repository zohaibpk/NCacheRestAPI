# NCache OpenSource REST API — Overview

A REST API wrapper for the **Alachisoft NCache OpenSource SDK** that exposes NCache's core caching operations over HTTP, making it accessible from any language or platform.

> **Note**: This is the OpenSource edition. For Tags, Groups, and other Enterprise features, see the [NCache Enterprise REST API](https://github.com/zohaibpk/ncache-rest-api).

## Base URL

```
http://localhost:5001
```

## Authentication Flow

### Step 1 — Connect

```http
POST /api/auth/connect
Content-Type: application/json

{
  "cacheName": "MyCache",
  "serverAddress": "192.168.1.100",
  "serverPort": 9800,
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

```http
Authorization: Bearer eyJhbGci...
```

### Step 3 — Disconnect

```http
DELETE /api/auth/disconnect
Authorization: Bearer eyJhbGci...
```

## Response Envelope

```json
{ "success": true,  "data": { ... }, "error": null }
{ "success": false, "data": null,    "error": "Descriptive error message" }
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

## Available Endpoints

| Group | Endpoints |
|-------|-----------|
| Auth | Connect, Disconnect, Status |
| Cache | Get, Add, Insert, Remove, Contains, Get-and-Remove |
| Bulk | GetBulk, AddBulk, InsertBulk, RemoveBulk |
| Admin | Stats, Count, Keys, Clear |

## API Reference

Visit [/swagger](/swagger) for the full interactive OpenAPI documentation.

## GitHub

[https://github.com/zohaibpk/ncache-rest-api](https://github.com/zohaibpk/ncache-rest-api)

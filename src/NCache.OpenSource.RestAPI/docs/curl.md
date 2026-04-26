# cURL Examples — NCache Enterprise REST API

All commands assume the API is running at `http://localhost:5000`. Replace `TOKEN` with the value returned by the connect call.

## Authentication

### Connect

```bash
curl -s -X POST http://localhost:5000/api/auth/connect \
  -H "Content-Type: application/json" \
  -d '{
    "cacheName": "MyCache",
    "serverAddress": "localhost",
    "serverPort": 9800,
    "tokenExpiryHours": 8
  }' | jq '.data.token'
```

Save the token:

```bash
TOKEN=$(curl -s -X POST http://localhost:5000/api/auth/connect \
  -H "Content-Type: application/json" \
  -d '{"cacheName":"MyCache","serverAddress":"localhost","serverPort":9800}' \
  | jq -r '.data.token')
```

### Connection Status

```bash
curl -s -H "Authorization: Bearer $TOKEN" \
  http://localhost:5000/api/auth/status | jq
```

### Disconnect

```bash
curl -s -X DELETE http://localhost:5000/api/auth/disconnect \
  -H "Authorization: Bearer $TOKEN"
```

---

## Cache Items

### Get item

```bash
curl -s http://localhost:5000/api/cache/user%3A1 \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Add item (fails if key exists)

```bash
curl -s -X POST http://localhost:5000/api/cache \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "key": "user:1",
    "value": { "id": 1, "name": "Alice", "email": "alice@example.com" },
    "expiry": { "type": "Absolute", "duration": "01:00:00" }
  }' | jq
```

### Insert / Upsert item

```bash
curl -s -X PUT http://localhost:5000/api/cache \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "key": "user:1",
    "value": { "id": 1, "name": "Alice Updated" },
    "expiry": { "type": "Sliding", "duration": "00:30:00" },
    "tags": ["premium", "active"],
    "group": "users",
    "subGroup": "premium"
  }' | jq
```

### Remove item

```bash
curl -s -X DELETE http://localhost:5000/api/cache/user%3A1 \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Contains (key exists)

```bash
curl -s -I http://localhost:5000/api/cache/user%3A1 \
  -H "Authorization: Bearer $TOKEN"
# 200 OK = exists | 404 = not found
```

### Get and Remove (atomic)

```bash
curl -s -X POST "http://localhost:5000/api/cache/user%3A1/get-and-remove" \
  -H "Authorization: Bearer $TOKEN" | jq
```

---

## Bulk Operations

### Bulk Get

```bash
curl -s -X POST http://localhost:5000/api/cache/bulk/get \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"keys": ["user:1", "user:2", "user:3"]}' | jq
```

### Bulk Insert (Upsert)

```bash
curl -s -X PUT http://localhost:5000/api/cache/bulk/insert \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "items": [
      { "key": "user:1", "value": { "name": "Alice" } },
      { "key": "user:2", "value": { "name": "Bob" }, "expiry": { "type": "Absolute", "duration": "02:00:00" } }
    ]
  }' | jq
```

### Bulk Remove

```bash
curl -s -X POST http://localhost:5000/api/cache/bulk/remove \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"keys": ["user:1", "user:2"]}' | jq
```

---

## Tags (Enterprise)

### Get keys by tag

```bash
curl -s -X POST http://localhost:5000/api/cache/tags/keys \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"tags": ["premium", "active"], "searchOption": "Any"}' | jq
```

`searchOption` values: `Any` (match at least one tag) | `All` (must match all tags)

### Get items by tag

```bash
curl -s -X POST http://localhost:5000/api/cache/tags/items \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"tags": ["sale"], "searchOption": "Any"}' | jq
```

### Remove items by tag

```bash
curl -s -X POST http://localhost:5000/api/cache/tags/remove \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"tags": ["expired"], "searchOption": "All"}' | jq
```

---

## Groups (Enterprise)

### Get group data

```bash
curl -s -X POST http://localhost:5000/api/cache/groups/items \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"group": "users", "subGroup": "premium"}' | jq
```

### Get group keys

```bash
curl -s -X POST http://localhost:5000/api/cache/groups/keys \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"group": "products"}' | jq
```

### Remove group

```bash
curl -s -X POST http://localhost:5000/api/cache/groups/remove \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"group": "users", "subGroup": "inactive"}' | jq
```

---

## Administration

### Cache statistics

```bash
curl -s http://localhost:5000/api/cache/admin/stats \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Item count

```bash
curl -s http://localhost:5000/api/cache/admin/count \
  -H "Authorization: Bearer $TOKEN" | jq '.data'
```

### List keys (paginated)

```bash
curl -s "http://localhost:5000/api/cache/admin/keys?skip=0&take=50" \
  -H "Authorization: Bearer $TOKEN" | jq '.data.keys'
```

### Clear cache

```bash
curl -s -X POST http://localhost:5000/api/cache/admin/clear \
  -H "Authorization: Bearer $TOKEN" | jq
```

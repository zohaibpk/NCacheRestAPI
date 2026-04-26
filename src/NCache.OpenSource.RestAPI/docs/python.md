# Python Client — NCache Enterprise REST API

## Prerequisites

```bash
pip install requests
```

## Client Implementation

```python
from __future__ import annotations
import requests
from urllib.parse import quote
from typing import Any, Optional


class NCacheClient:
    """Thin client for the NCache Enterprise REST API."""

    def __init__(self, base_url: str = "http://localhost:5000"):
        self._base = base_url.rstrip("/")
        self._session = requests.Session()
        self._token: Optional[str] = None

    # ── Auth ──────────────────────────────────────────────────────────────────

    def connect(
        self,
        cache_name: str,
        server_address: str,
        server_port: int = 9800,
        ncache_username: Optional[str] = None,
        ncache_password: Optional[str] = None,
        token_expiry_hours: int = 8,
    ) -> str:
        payload = {
            "cacheName": cache_name,
            "serverAddress": server_address,
            "serverPort": server_port,
            "tokenExpiryHours": token_expiry_hours,
        }
        if ncache_username:
            payload["ncacheUsername"] = ncache_username
            payload["ncachePassword"] = ncache_password or ""

        resp = self._session.post(f"{self._base}/api/auth/connect", json=payload)
        resp.raise_for_status()
        self._token = resp.json()["data"]["token"]
        self._session.headers.update({"Authorization": f"Bearer {self._token}"})
        return self._token

    def disconnect(self) -> None:
        self._session.delete(f"{self._base}/api/auth/disconnect")
        self._session.headers.pop("Authorization", None)
        self._token = None

    def status(self) -> dict:
        return self._session.get(f"{self._base}/api/auth/status").json()["data"]

    # ── CRUD ──────────────────────────────────────────────────────────────────

    def get(self, key: str) -> Optional[Any]:
        resp = self._session.get(f"{self._base}/api/cache/{quote(key, safe='')}")
        if resp.status_code == 404:
            return None
        resp.raise_for_status()
        return resp.json()["data"]["value"]

    def add(
        self,
        key: str,
        value: Any,
        expiry_type: Optional[str] = None,
        duration: Optional[str] = None,
        tags: Optional[list[str]] = None,
        group: Optional[str] = None,
        sub_group: Optional[str] = None,
    ) -> bool:
        payload = self._build_payload(key, value, expiry_type, duration, tags, group, sub_group)
        resp = self._session.post(f"{self._base}/api/cache", json=payload)
        return resp.status_code == 201

    def insert(
        self,
        key: str,
        value: Any,
        expiry_type: Optional[str] = None,
        duration: Optional[str] = None,
        tags: Optional[list[str]] = None,
        group: Optional[str] = None,
        sub_group: Optional[str] = None,
    ) -> None:
        payload = self._build_payload(key, value, expiry_type, duration, tags, group, sub_group)
        self._session.put(f"{self._base}/api/cache", json=payload).raise_for_status()

    def remove(self, key: str) -> bool:
        resp = self._session.delete(f"{self._base}/api/cache/{quote(key, safe='')}")
        return resp.status_code == 200

    def contains(self, key: str) -> bool:
        resp = self._session.head(f"{self._base}/api/cache/{quote(key, safe='')}")
        return resp.status_code == 200

    def get_and_remove(self, key: str) -> Optional[Any]:
        resp = self._session.post(f"{self._base}/api/cache/{quote(key, safe='')}/get-and-remove")
        if resp.status_code == 404:
            return None
        resp.raise_for_status()
        return resp.json()["data"]["value"]

    # ── Bulk ──────────────────────────────────────────────────────────────────

    def get_bulk(self, keys: list[str]) -> dict[str, Any]:
        resp = self._session.post(f"{self._base}/api/cache/bulk/get", json={"keys": keys})
        resp.raise_for_status()
        return resp.json()["data"]["items"]

    def insert_bulk(self, items: list[dict]) -> dict:
        resp = self._session.put(f"{self._base}/api/cache/bulk/insert", json={"items": items})
        resp.raise_for_status()
        return resp.json()["data"]

    def remove_bulk(self, keys: list[str]) -> dict:
        resp = self._session.post(f"{self._base}/api/cache/bulk/remove", json={"keys": keys})
        resp.raise_for_status()
        return resp.json()["data"]

    # ── Admin ─────────────────────────────────────────────────────────────────

    def count(self) -> int:
        return self._session.get(f"{self._base}/api/cache/admin/count").json()["data"]

    def stats(self) -> dict:
        return self._session.get(f"{self._base}/api/cache/admin/stats").json()["data"]

    def keys(self, skip: int = 0, take: int = 100) -> list[str]:
        resp = self._session.get(f"{self._base}/api/cache/admin/keys",
                                  params={"skip": skip, "take": take})
        return resp.json()["data"]["keys"]

    def clear(self) -> None:
        self._session.post(f"{self._base}/api/cache/admin/clear").raise_for_status()

    # ── Tags (Enterprise) ─────────────────────────────────────────────────────

    def get_keys_by_tag(self, tags: list[str], search_option: str = "Any") -> list[str]:
        resp = self._session.post(f"{self._base}/api/cache/tags/keys",
                                   json={"tags": tags, "searchOption": search_option})
        return resp.json()["data"]

    def get_by_tag(self, tags: list[str], search_option: str = "Any") -> dict:
        resp = self._session.post(f"{self._base}/api/cache/tags/items",
                                   json={"tags": tags, "searchOption": search_option})
        return resp.json()["data"]["items"]

    def remove_by_tag(self, tags: list[str], search_option: str = "Any") -> None:
        self._session.post(f"{self._base}/api/cache/tags/remove",
                            json={"tags": tags, "searchOption": search_option}).raise_for_status()

    # ── Groups (Enterprise) ───────────────────────────────────────────────────

    def get_group_data(self, group: str, sub_group: Optional[str] = None) -> dict:
        resp = self._session.post(f"{self._base}/api/cache/groups/items",
                                   json={"group": group, "subGroup": sub_group})
        return resp.json()["data"]["items"]

    def remove_group(self, group: str, sub_group: Optional[str] = None) -> None:
        self._session.post(f"{self._base}/api/cache/groups/remove",
                            json={"group": group, "subGroup": sub_group}).raise_for_status()

    # ── Context manager ───────────────────────────────────────────────────────

    def __enter__(self): return self
    def __exit__(self, *_): self.disconnect()

    # ── Helpers ───────────────────────────────────────────────────────────────

    @staticmethod
    def _build_payload(key, value, expiry_type, duration, tags, group, sub_group) -> dict:
        payload: dict = {"key": key, "value": value}
        if expiry_type and duration:
            payload["expiry"] = {"type": expiry_type, "duration": duration}
        if tags:
            payload["tags"] = tags
        if group:
            payload["group"] = group
        if sub_group:
            payload["subGroup"] = sub_group
        return payload
```

## Usage Examples

```python
with NCacheClient("http://localhost:5000") as client:

    # Connect
    client.connect("MyCache", "localhost")

    # Insert with 1-hour absolute expiry
    client.insert("user:1", {"id": 1, "name": "Alice"}, expiry_type="Absolute", duration="01:00:00")

    # Insert with tags and group
    client.insert(
        "product:42",
        {"id": 42, "name": "Widget", "price": 9.99},
        tags=["electronics", "sale"],
        group="products",
        sub_group="electronics",
    )

    # Get a value
    user = client.get("user:1")
    print(user)  # {'id': 1, 'name': 'Alice'}

    # Check existence
    print(client.contains("user:1"))  # True

    # Bulk operations
    results = client.get_bulk(["user:1", "user:2", "user:3"])
    for key, val in results.items():
        print(f"{key}: {val}")

    # Tag operations (Enterprise)
    keys = client.get_keys_by_tag(["sale"], search_option="Any")
    print(keys)

    # Admin
    print(f"Total items: {client.count()}")
    print(client.stats())

    # Remove
    client.remove("user:1")
```

## Async Version (aiohttp)

```python
import aiohttp
from urllib.parse import quote

class AsyncNCacheClient:
    def __init__(self, base_url: str = "http://localhost:5000"):
        self._base = base_url.rstrip("/")
        self._session: aiohttp.ClientSession | None = None
        self._token: str | None = None

    async def __aenter__(self):
        self._session = aiohttp.ClientSession()
        return self

    async def __aexit__(self, *_):
        await self.disconnect()
        await self._session.close()

    async def connect(self, cache_name: str, server_address: str, server_port: int = 9800):
        async with self._session.post(f"{self._base}/api/auth/connect", json={
            "cacheName": cache_name, "serverAddress": server_address, "serverPort": server_port
        }) as resp:
            data = await resp.json()
            self._token = data["data"]["token"]
            self._session.headers.update({"Authorization": f"Bearer {self._token}"})

    async def disconnect(self):
        if self._token:
            await self._session.delete(f"{self._base}/api/auth/disconnect")
            self._token = None

    async def get(self, key: str):
        async with self._session.get(f"{self._base}/api/cache/{quote(key, safe='')}") as resp:
            if resp.status == 404: return None
            data = await resp.json()
            return data["data"]["value"]

    async def insert(self, key: str, value):
        await self._session.put(f"{self._base}/api/cache", json={"key": key, "value": value})
```

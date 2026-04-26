# JavaScript / Node.js Client — NCache Enterprise REST API

Works in both **Node.js** (using `node-fetch` or built-in `fetch` in Node 18+) and the **browser**.

## Node.js Setup

```bash
# Node 18+ has fetch built-in; for earlier versions:
npm install node-fetch
```

## Client Implementation

```javascript
// ncache-client.js
class NCacheClient {
  constructor(baseUrl = 'http://localhost:5000') {
    this.baseUrl = baseUrl.replace(/\/$/, '');
    this.token   = null;
    this.headers = { 'Content-Type': 'application/json' };
  }

  // ── Auth ────────────────────────────────────────────────────────────────────

  async connect(cacheName, serverAddress, serverPort = 9800, options = {}) {
    const res = await this._post('/api/auth/connect', {
      cacheName,
      serverAddress,
      serverPort,
      ncacheUsername:  options.username  ?? undefined,
      ncachePassword:  options.password  ?? undefined,
      tokenExpiryHours: options.expiryHours ?? 8,
    }, false);

    this.token = res.data.token;
    this.headers['Authorization'] = `Bearer ${this.token}`;
    return res.data;
  }

  async disconnect() {
    await this._fetch('DELETE', '/api/auth/disconnect');
    this.token = null;
    delete this.headers['Authorization'];
  }

  async status() {
    return (await this._fetch('GET', '/api/auth/status')).data;
  }

  // ── CRUD ────────────────────────────────────────────────────────────────────

  async get(key) {
    const res = await fetch(`${this.baseUrl}/api/cache/${encodeURIComponent(key)}`, {
      headers: this.headers,
    });
    if (res.status === 404) return null;
    const body = await res.json();
    return body.data.value;
  }

  async add(key, value, options = {}) {
    const res = await fetch(`${this.baseUrl}/api/cache`, {
      method: 'POST',
      headers: this.headers,
      body: JSON.stringify(this._buildPayload(key, value, options)),
    });
    return res.status === 201;
  }

  async insert(key, value, options = {}) {
    await this._fetch('PUT', '/api/cache', this._buildPayload(key, value, options));
  }

  async remove(key) {
    const res = await fetch(`${this.baseUrl}/api/cache/${encodeURIComponent(key)}`, {
      method: 'DELETE',
      headers: this.headers,
    });
    return res.ok;
  }

  async contains(key) {
    const res = await fetch(`${this.baseUrl}/api/cache/${encodeURIComponent(key)}`, {
      method: 'HEAD',
      headers: this.headers,
    });
    return res.ok;
  }

  async getAndRemove(key) {
    const res = await this._fetch('POST', `/api/cache/${encodeURIComponent(key)}/get-and-remove`);
    return res?.data?.value ?? null;
  }

  // ── Bulk ────────────────────────────────────────────────────────────────────

  async getBulk(keys) {
    const res = await this._post('/api/cache/bulk/get', { keys });
    return res.data.items;
  }

  async insertBulk(items) {
    const res = await this._fetch('PUT', '/api/cache/bulk/insert', { items });
    return res.data;
  }

  async removeBulk(keys) {
    const res = await this._post('/api/cache/bulk/remove', { keys });
    return res.data;
  }

  // ── Admin ────────────────────────────────────────────────────────────────────

  async count() {
    return (await this._fetch('GET', '/api/cache/admin/count')).data;
  }

  async stats() {
    return (await this._fetch('GET', '/api/cache/admin/stats')).data;
  }

  async keys(skip = 0, take = 100) {
    return (await this._fetch('GET', `/api/cache/admin/keys?skip=${skip}&take=${take}`)).data.keys;
  }

  async clear() {
    await this._post('/api/cache/admin/clear', {});
  }

  // ── Tags (Enterprise) ────────────────────────────────────────────────────────

  async getKeysByTag(tags, searchOption = 'Any') {
    return (await this._post('/api/cache/tags/keys', { tags, searchOption })).data;
  }

  async getByTag(tags, searchOption = 'Any') {
    return (await this._post('/api/cache/tags/items', { tags, searchOption })).data.items;
  }

  async removeByTag(tags, searchOption = 'Any') {
    await this._post('/api/cache/tags/remove', { tags, searchOption });
  }

  // ── Groups (Enterprise) ──────────────────────────────────────────────────────

  async getGroupData(group, subGroup = undefined) {
    return (await this._post('/api/cache/groups/items', { group, subGroup })).data.items;
  }

  async getGroupKeys(group, subGroup = undefined) {
    return (await this._post('/api/cache/groups/keys', { group, subGroup })).data;
  }

  async removeGroup(group, subGroup = undefined) {
    await this._post('/api/cache/groups/remove', { group, subGroup });
  }

  // ── Internals ────────────────────────────────────────────────────────────────

  _buildPayload(key, value, opts) {
    const payload = { key, value };
    if (opts.expiryType) payload.expiry = { type: opts.expiryType, duration: opts.duration };
    if (opts.tags)       payload.tags   = opts.tags;
    if (opts.group)      payload.group  = opts.group;
    if (opts.subGroup)   payload.subGroup = opts.subGroup;
    return payload;
  }

  async _fetch(method, path, body) {
    const res = await fetch(`${this.baseUrl}${path}`, {
      method,
      headers: this.headers,
      body: body ? JSON.stringify(body) : undefined,
    });
    if (!res.ok && res.status !== 404) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err.error ?? `HTTP ${res.status}`);
    }
    return res.status === 204 ? null : res.json();
  }

  _post(path, body, auth = true) {
    return this._fetch('POST', path, body);
  }
}

module.exports = { NCacheClient };
```

## Usage Examples

```javascript
const { NCacheClient } = require('./ncache-client');

async function main() {
  const client = new NCacheClient('http://localhost:5000');

  // Connect
  await client.connect('MyCache', 'localhost');

  // Insert with 30-minute sliding expiry and tags
  await client.insert('product:99', { id: 99, name: 'Widget', price: 9.99 }, {
    expiryType: 'Sliding',
    duration: '00:30:00',
    tags: ['electronics', 'sale'],
    group: 'products',
  });

  // Get a value
  const product = await client.get('product:99');
  console.log(product); // { id: 99, name: 'Widget', price: 9.99 }

  // Existence check
  const exists = await client.contains('product:99');
  console.log(exists); // true

  // Bulk get
  const bulk = await client.getBulk(['product:99', 'product:100']);
  console.log(bulk);

  // Tag operations
  const taggedKeys = await client.getKeysByTag(['sale'], 'Any');
  console.log(taggedKeys);

  // Admin
  const count = await client.count();
  console.log(`Items: ${count}`);

  const stats = await client.stats();
  console.log(stats);

  // Disconnect
  await client.disconnect();
}

main().catch(console.error);
```

## TypeScript Version

```typescript
interface InsertOptions {
  expiryType?: 'None' | 'Absolute' | 'Sliding';
  duration?: string;          // "HH:MM:SS"
  tags?: string[];
  group?: string;
  subGroup?: string;
}

interface ConnectOptions {
  username?: string;
  password?: string;
  expiryHours?: number;
}

// Install types: npm install -D @types/node
// The client above is compatible as-is with TypeScript; add type annotations as needed.
```

## Browser (ES Module)

```html
<script type="module">
  import { NCacheClient } from './ncache-client.js';

  const client = new NCacheClient('http://localhost:5000');
  await client.connect('MyCache', 'localhost');

  const value = await client.get('user:1');
  console.log(value);
</script>
```

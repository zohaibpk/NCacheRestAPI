# PHP Client — NCache Enterprise REST API

## Prerequisites

```bash
composer require guzzlehttp/guzzle
```

## Client Implementation

```php
<?php
// NCacheClient.php
require_once 'vendor/autoload.php';

use GuzzleHttp\Client;
use GuzzleHttp\Exception\ClientException;

class NCacheClient
{
    private Client $http;
    private string $baseUrl;
    private ?string $token = null;

    public function __construct(string $baseUrl = 'http://localhost:5000')
    {
        $this->baseUrl = rtrim($baseUrl, '/');
        $this->http = new Client(['base_uri' => $this->baseUrl]);
    }

    // ── Auth ──────────────────────────────────────────────────────────────────

    public function connect(
        string $cacheName,
        string $serverAddress,
        int $serverPort = 9800,
        ?string $ncacheUsername = null,
        ?string $ncachePassword = null,
        int $tokenExpiryHours = 8
    ): array {
        $payload = [
            'cacheName'        => $cacheName,
            'serverAddress'    => $serverAddress,
            'serverPort'       => $serverPort,
            'tokenExpiryHours' => $tokenExpiryHours,
        ];
        if ($ncacheUsername) {
            $payload['ncacheUsername'] = $ncacheUsername;
            $payload['ncachePassword'] = $ncachePassword ?? '';
        }

        $resp = $this->http->post('/api/auth/connect', ['json' => $payload]);
        $body = json_decode($resp->getBody(), true);
        $this->token = $body['data']['token'];
        return $body['data'];
    }

    public function disconnect(): void
    {
        $this->request('DELETE', '/api/auth/disconnect');
        $this->token = null;
    }

    // ── CRUD ──────────────────────────────────────────────────────────────────

    public function get(string $key): mixed
    {
        try {
            $resp = $this->http->get(
                '/api/cache/' . rawurlencode($key),
                ['headers' => $this->authHeaders()]
            );
            $body = json_decode($resp->getBody(), true);
            return $body['data']['value'];
        } catch (ClientException $e) {
            if ($e->getResponse()->getStatusCode() === 404) return null;
            throw $e;
        }
    }

    public function add(string $key, mixed $value, array $options = []): bool
    {
        try {
            $this->http->post('/api/cache', [
                'headers' => $this->authHeaders(),
                'json'    => $this->buildPayload($key, $value, $options),
            ]);
            return true;
        } catch (ClientException $e) {
            if ($e->getResponse()->getStatusCode() === 409) return false;
            throw $e;
        }
    }

    public function insert(string $key, mixed $value, array $options = []): void
    {
        $this->http->put('/api/cache', [
            'headers' => $this->authHeaders(),
            'json'    => $this->buildPayload($key, $value, $options),
        ]);
    }

    public function remove(string $key): bool
    {
        try {
            $this->http->delete(
                '/api/cache/' . rawurlencode($key),
                ['headers' => $this->authHeaders()]
            );
            return true;
        } catch (ClientException $e) {
            if ($e->getResponse()->getStatusCode() === 404) return false;
            throw $e;
        }
    }

    public function contains(string $key): bool
    {
        try {
            $this->http->head(
                '/api/cache/' . rawurlencode($key),
                ['headers' => $this->authHeaders()]
            );
            return true;
        } catch (ClientException $e) {
            return false;
        }
    }

    // ── Bulk ──────────────────────────────────────────────────────────────────

    public function getBulk(array $keys): array
    {
        $resp = $this->http->post('/api/cache/bulk/get', [
            'headers' => $this->authHeaders(),
            'json'    => ['keys' => $keys],
        ]);
        $body = json_decode($resp->getBody(), true);
        return $body['data']['items'];
    }

    public function insertBulk(array $items): array
    {
        $resp = $this->http->put('/api/cache/bulk/insert', [
            'headers' => $this->authHeaders(),
            'json'    => ['items' => $items],
        ]);
        return json_decode($resp->getBody(), true)['data'];
    }

    public function removeBulk(array $keys): array
    {
        $resp = $this->http->post('/api/cache/bulk/remove', [
            'headers' => $this->authHeaders(),
            'json'    => ['keys' => $keys],
        ]);
        return json_decode($resp->getBody(), true)['data'];
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public function count(): int
    {
        $body = $this->request('GET', '/api/cache/admin/count');
        return (int) $body['data'];
    }

    public function stats(): array
    {
        return $this->request('GET', '/api/cache/admin/stats')['data'];
    }

    public function keys(int $skip = 0, int $take = 100): array
    {
        $body = $this->request('GET', "/api/cache/admin/keys?skip=$skip&take=$take");
        return $body['data']['keys'];
    }

    public function clear(): void
    {
        $this->http->post('/api/cache/admin/clear', ['headers' => $this->authHeaders()]);
    }

    // ── Tags (Enterprise) ─────────────────────────────────────────────────────

    public function getKeysByTag(array $tags, string $searchOption = 'Any'): array
    {
        $body = $this->postJson('/api/cache/tags/keys', compact('tags', 'searchOption'));
        return $body['data'];
    }

    public function getByTag(array $tags, string $searchOption = 'Any'): array
    {
        $body = $this->postJson('/api/cache/tags/items', compact('tags', 'searchOption'));
        return $body['data']['items'];
    }

    public function removeByTag(array $tags, string $searchOption = 'Any'): void
    {
        $this->postJson('/api/cache/tags/remove', compact('tags', 'searchOption'));
    }

    // ── Groups (Enterprise) ───────────────────────────────────────────────────

    public function getGroupData(string $group, ?string $subGroup = null): array
    {
        $body = $this->postJson('/api/cache/groups/items', ['group' => $group, 'subGroup' => $subGroup]);
        return $body['data']['items'];
    }

    public function removeGroup(string $group, ?string $subGroup = null): void
    {
        $this->postJson('/api/cache/groups/remove', ['group' => $group, 'subGroup' => $subGroup]);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private function authHeaders(): array
    {
        return ['Authorization' => "Bearer {$this->token}", 'Content-Type' => 'application/json'];
    }

    private function request(string $method, string $path): array
    {
        $resp = $this->http->request($method, $path, ['headers' => $this->authHeaders()]);
        return json_decode($resp->getBody(), true);
    }

    private function postJson(string $path, array $data): array
    {
        $resp = $this->http->post($path, ['headers' => $this->authHeaders(), 'json' => $data]);
        return json_decode($resp->getBody(), true);
    }

    private function buildPayload(string $key, mixed $value, array $opts): array
    {
        $payload = ['key' => $key, 'value' => $value];
        if (!empty($opts['expiryType'])) {
            $payload['expiry'] = ['type' => $opts['expiryType'], 'duration' => $opts['duration']];
        }
        if (!empty($opts['tags']))     $payload['tags']     = $opts['tags'];
        if (!empty($opts['group']))    $payload['group']    = $opts['group'];
        if (!empty($opts['subGroup'])) $payload['subGroup'] = $opts['subGroup'];
        return $payload;
    }
}
```

## Usage Examples

```php
<?php
require_once 'NCacheClient.php';

$client = new NCacheClient('http://localhost:5000');

// Connect
$client->connect('MyCache', 'localhost');

// Insert with absolute expiry
$client->insert('session:abc', ['userId' => 42, 'role' => 'admin'], [
    'expiryType' => 'Absolute',
    'duration'   => '08:00:00',
]);

// Insert with tags
$client->insert('product:1', ['name' => 'Widget', 'price' => 9.99], [
    'tags'  => ['electronics', 'sale'],
    'group' => 'products',
]);

// Retrieve
$session = $client->get('session:abc');
var_dump($session);

// Bulk get
$items = $client->getBulk(['product:1', 'product:2', 'product:3']);
foreach ($items as $key => $value) {
    echo "$key: " . json_encode($value) . PHP_EOL;
}

// Tag operations
$saleKeys = $client->getKeysByTag(['sale'], 'Any');
print_r($saleKeys);

// Admin
echo "Items in cache: " . $client->count() . PHP_EOL;
print_r($client->stats());

// Remove
$client->remove('session:abc');

// Disconnect
$client->disconnect();
```

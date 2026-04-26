# Go Client — NCache Enterprise REST API

## Prerequisites

```bash
go get github.com/go-resty/resty/v2
```

Or use the standard `net/http` — both examples are provided below.

## Client Implementation

```go
// ncache/client.go
package ncache

import (
    "encoding/json"
    "fmt"
    "net/http"
    "net/url"
    "strings"
    "time"
)

type Client struct {
    baseURL string
    token   string
    http    *http.Client
}

type apiResponse[T any] struct {
    Success bool   `json:"success"`
    Data    T      `json:"data"`
    Error   string `json:"error"`
}

type connectResponse struct {
    Token         string    `json:"token"`
    ExpiresAt     time.Time `json:"expiresAt"`
    CacheName     string    `json:"cacheName"`
    ServerAddress string    `json:"serverAddress"`
    ServerPort    int       `json:"serverPort"`
}

type ConnectOptions struct {
    NcacheUsername  string
    NcachePassword  string
    TokenExpiryHours int
}

type InsertOptions struct {
    ExpiryType string
    Duration   string   // "HH:MM:SS"
    Tags       []string
    Group      string
    SubGroup   string
}

// New creates a client for the NCache REST API.
func New(baseURL string) *Client {
    return &Client{
        baseURL: strings.TrimRight(baseURL, "/"),
        http:    &http.Client{Timeout: 30 * time.Second},
    }
}

// ── Auth ──────────────────────────────────────────────────────────────────────

func (c *Client) Connect(cacheName, serverAddress string, serverPort int, opts *ConnectOptions) error {
    expiryHours := 8
    payload := map[string]any{
        "cacheName":        cacheName,
        "serverAddress":    serverAddress,
        "serverPort":       serverPort,
        "tokenExpiryHours": expiryHours,
    }
    if opts != nil {
        if opts.TokenExpiryHours > 0 {
            payload["tokenExpiryHours"] = opts.TokenExpiryHours
        }
        if opts.NcacheUsername != "" {
            payload["ncacheUsername"] = opts.NcacheUsername
            payload["ncachePassword"] = opts.NcachePassword
        }
    }

    var resp apiResponse[connectResponse]
    if err := c.post("/api/auth/connect", payload, &resp, false); err != nil {
        return err
    }
    c.token = resp.Data.Token
    return nil
}

func (c *Client) Disconnect() error {
    return c.doRequest("DELETE", "/api/auth/disconnect", nil, nil)
}

// ── CRUD ──────────────────────────────────────────────────────────────────────

func (c *Client) Get(key string) (json.RawMessage, error) {
    type cacheItem struct {
        Found bool            `json:"found"`
        Value json.RawMessage `json:"value"`
    }
    var resp apiResponse[cacheItem]
    err := c.doRequest("GET", "/api/cache/"+url.PathEscape(key), nil, &resp)
    if err != nil {
        return nil, err
    }
    if !resp.Data.Found {
        return nil, nil
    }
    return resp.Data.Value, nil
}

func (c *Client) Add(key string, value any, opts *InsertOptions) (bool, error) {
    payload := c.buildPayload(key, value, opts)
    var resp apiResponse[any]
    err := c.post("/api/cache", payload, &resp, true)
    return resp.Success, err
}

func (c *Client) Insert(key string, value any, opts *InsertOptions) error {
    payload := c.buildPayload(key, value, opts)
    return c.put("/api/cache", payload, nil)
}

func (c *Client) Remove(key string) (bool, error) {
    err := c.doRequest("DELETE", "/api/cache/"+url.PathEscape(key), nil, nil)
    if err != nil {
        return false, err
    }
    return true, nil
}

func (c *Client) Contains(key string) (bool, error) {
    req, _ := http.NewRequest("HEAD", c.baseURL+"/api/cache/"+url.PathEscape(key), nil)
    req.Header.Set("Authorization", "Bearer "+c.token)
    resp, err := c.http.Do(req)
    if err != nil {
        return false, err
    }
    defer resp.Body.Close()
    return resp.StatusCode == http.StatusOK, nil
}

// ── Bulk ──────────────────────────────────────────────────────────────────────

func (c *Client) GetBulk(keys []string) (map[string]json.RawMessage, error) {
    type bulkGetResp struct {
        Items      map[string]json.RawMessage `json:"items"`
        FoundCount int                        `json:"foundCount"`
        MissCount  int                        `json:"missCount"`
    }
    var resp apiResponse[bulkGetResp]
    if err := c.post("/api/cache/bulk/get", map[string]any{"keys": keys}, &resp, true); err != nil {
        return nil, err
    }
    return resp.Data.Items, nil
}

func (c *Client) InsertBulk(items []map[string]any) error {
    return c.put("/api/cache/bulk/insert", map[string]any{"items": items}, nil)
}

func (c *Client) RemoveBulk(keys []string) error {
    return c.post("/api/cache/bulk/remove", map[string]any{"keys": keys}, nil, true)
}

// ── Admin ─────────────────────────────────────────────────────────────────────

func (c *Client) Count() (int64, error) {
    var resp apiResponse[int64]
    if err := c.doRequest("GET", "/api/cache/admin/count", nil, &resp); err != nil {
        return 0, err
    }
    return resp.Data, nil
}

func (c *Client) Clear() error {
    return c.post("/api/cache/admin/clear", map[string]any{}, nil, true)
}

// ── Tags (Enterprise) ─────────────────────────────────────────────────────────

func (c *Client) GetKeysByTag(tags []string, searchOption string) ([]string, error) {
    var resp apiResponse[[]string]
    err := c.post("/api/cache/tags/keys",
        map[string]any{"tags": tags, "searchOption": searchOption}, &resp, true)
    return resp.Data, err
}

func (c *Client) RemoveByTag(tags []string, searchOption string) error {
    return c.post("/api/cache/tags/remove",
        map[string]any{"tags": tags, "searchOption": searchOption}, nil, true)
}

// ── Internals ─────────────────────────────────────────────────────────────────

func (c *Client) buildPayload(key string, value any, opts *InsertOptions) map[string]any {
    payload := map[string]any{"key": key, "value": value}
    if opts != nil {
        if opts.ExpiryType != "" && opts.Duration != "" {
            payload["expiry"] = map[string]any{"type": opts.ExpiryType, "duration": opts.Duration}
        }
        if len(opts.Tags) > 0 { payload["tags"] = opts.Tags }
        if opts.Group != ""   { payload["group"] = opts.Group }
        if opts.SubGroup != "" { payload["subGroup"] = opts.SubGroup }
    }
    return payload
}

func (c *Client) post(path string, body any, out any, auth bool) error {
    b, _ := json.Marshal(body)
    req, _ := http.NewRequest("POST", c.baseURL+path, strings.NewReader(string(b)))
    req.Header.Set("Content-Type", "application/json")
    if auth && c.token != "" {
        req.Header.Set("Authorization", "Bearer "+c.token)
    }
    resp, err := c.http.Do(req)
    if err != nil {
        return err
    }
    defer resp.Body.Close()
    if out == nil {
        return nil
    }
    return json.NewDecoder(resp.Body).Decode(out)
}

func (c *Client) put(path string, body any, out any) error {
    b, _ := json.Marshal(body)
    req, _ := http.NewRequest("PUT", c.baseURL+path, strings.NewReader(string(b)))
    req.Header.Set("Content-Type", "application/json")
    req.Header.Set("Authorization", "Bearer "+c.token)
    resp, err := c.http.Do(req)
    if err != nil {
        return err
    }
    defer resp.Body.Close()
    if out != nil {
        return json.NewDecoder(resp.Body).Decode(out)
    }
    return nil
}

func (c *Client) doRequest(method, path string, body, out any) error {
    var bodyReader *strings.Reader
    if body != nil {
        b, _ := json.Marshal(body)
        bodyReader = strings.NewReader(string(b))
    }
    req, _ := http.NewRequest(method, c.baseURL+path, bodyReader)
    req.Header.Set("Content-Type", "application/json")
    if c.token != "" {
        req.Header.Set("Authorization", "Bearer "+c.token)
    }
    resp, err := c.http.Do(req)
    if err != nil {
        return err
    }
    defer resp.Body.Close()
    if resp.StatusCode >= 400 {
        return fmt.Errorf("HTTP %d", resp.StatusCode)
    }
    if out != nil {
        return json.NewDecoder(resp.Body).Decode(out)
    }
    return nil
}
```

## Usage Examples

```go
package main

import (
    "fmt"
    "log"
    "ncache"
)

func main() {
    client := ncache.New("http://localhost:5000")

    // Connect
    if err := client.Connect("MyCache", "localhost", 9800, nil); err != nil {
        log.Fatal(err)
    }
    defer client.Disconnect()

    // Insert with 1-hour absolute expiry
    err := client.Insert("user:1", map[string]any{"id": 1, "name": "Alice"}, &ncache.InsertOptions{
        ExpiryType: "Absolute",
        Duration:   "01:00:00",
        Tags:       []string{"premium", "active"},
        Group:      "users",
    })
    if err != nil {
        log.Fatal(err)
    }

    // Get value
    val, err := client.Get("user:1")
    fmt.Printf("user:1 = %s\n", val)

    // Existence check
    exists, _ := client.Contains("user:1")
    fmt.Printf("exists: %v\n", exists)

    // Bulk get
    bulk, _ := client.GetBulk([]string{"user:1", "user:2"})
    for k, v := range bulk {
        fmt.Printf("%s: %s\n", k, v)
    }

    // Tag operations
    keys, _ := client.GetKeysByTag([]string{"premium"}, "Any")
    fmt.Printf("premium users: %v\n", keys)

    // Count
    count, _ := client.Count()
    fmt.Printf("total items: %d\n", count)

    // Remove
    client.Remove("user:1")
}
```

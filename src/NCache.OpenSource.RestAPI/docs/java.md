# Java Client — NCache Enterprise REST API

## Prerequisites

- Java 11+
- Add to `pom.xml`:

```xml
<dependencies>
  <dependency>
    <groupId>com.squareup.okhttp3</groupId>
    <artifactId>okhttp</artifactId>
    <version>4.12.0</version>
  </dependency>
  <dependency>
    <groupId>com.google.code.gson</groupId>
    <artifactId>gson</artifactId>
    <version>2.10.1</version>
  </dependency>
</dependencies>
```

## Client Implementation

```java
import com.google.gson.*;
import okhttp3.*;
import java.io.IOException;
import java.util.*;

public class NCacheClient implements AutoCloseable {

    private static final MediaType JSON = MediaType.get("application/json");

    private final OkHttpClient http = new OkHttpClient();
    private final String baseUrl;
    private final Gson gson = new Gson();
    private String token;

    public NCacheClient(String baseUrl) {
        this.baseUrl = baseUrl.replaceAll("/$", "");
    }

    // ── Auth ──────────────────────────────────────────────────────────────────

    public void connect(String cacheName, String serverAddress, int serverPort) throws IOException {
        Map<String, Object> body = new LinkedHashMap<>();
        body.put("cacheName", cacheName);
        body.put("serverAddress", serverAddress);
        body.put("serverPort", serverPort);
        body.put("tokenExpiryHours", 8);

        JsonObject resp = post("/api/auth/connect", gson.toJson(body));
        token = resp.getAsJsonObject("data").get("token").getAsString();
    }

    public void disconnect() throws IOException {
        delete("/api/auth/disconnect");
        token = null;
    }

    // ── CRUD ──────────────────────────────────────────────────────────────────

    public JsonElement get(String key) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + "/api/cache/" + encode(key))
            .addHeader("Authorization", "Bearer " + token)
            .get().build();

        try (Response resp = http.newCall(req).execute()) {
            if (resp.code() == 404) return JsonNull.INSTANCE;
            JsonObject body = gson.fromJson(resp.body().string(), JsonObject.class);
            return body.getAsJsonObject("data").get("value");
        }
    }

    public void insert(String key, Object value) throws IOException {
        insert(key, value, null, 0);
    }

    public void insert(String key, Object value, String expiryType, int durationSeconds) throws IOException {
        Map<String, Object> body = new LinkedHashMap<>();
        body.put("key", key);
        body.put("value", value);
        if (expiryType != null) {
            Map<String, Object> expiry = new LinkedHashMap<>();
            expiry.put("type", expiryType);
            expiry.put("duration", formatDuration(durationSeconds));
            body.put("expiry", expiry);
        }
        put("/api/cache", gson.toJson(body));
    }

    public boolean add(String key, Object value) throws IOException {
        Map<String, Object> body = new LinkedHashMap<>();
        body.put("key", key);
        body.put("value", value);
        Request req = new Request.Builder()
            .url(baseUrl + "/api/cache")
            .addHeader("Authorization", "Bearer " + token)
            .post(RequestBody.create(gson.toJson(body), JSON))
            .build();
        try (Response resp = http.newCall(req).execute()) {
            return resp.isSuccessful();
        }
    }

    public boolean remove(String key) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + "/api/cache/" + encode(key))
            .addHeader("Authorization", "Bearer " + token)
            .delete().build();
        try (Response resp = http.newCall(req).execute()) {
            return resp.isSuccessful();
        }
    }

    public boolean contains(String key) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + "/api/cache/" + encode(key))
            .addHeader("Authorization", "Bearer " + token)
            .head().build();
        try (Response resp = http.newCall(req).execute()) {
            return resp.isSuccessful();
        }
    }

    // ── Bulk ──────────────────────────────────────────────────────────────────

    public Map<String, JsonElement> getBulk(String[] keys) throws IOException {
        Map<String, Object> body = new LinkedHashMap<>();
        body.put("keys", keys);
        JsonObject resp = post("/api/cache/bulk/get", gson.toJson(body));
        JsonObject items = resp.getAsJsonObject("data").getAsJsonObject("items");

        Map<String, JsonElement> result = new LinkedHashMap<>();
        for (Map.Entry<String, JsonElement> entry : items.entrySet())
            result.put(entry.getKey(), entry.getValue());
        return result;
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public long count() throws IOException {
        JsonObject resp = getJson("/api/cache/admin/count");
        return resp.get("data").getAsLong();
    }

    public void clear() throws IOException {
        post("/api/cache/admin/clear", "{}");
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    private JsonObject post(String path, String json) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + path)
            .addHeader("Authorization", token != null ? "Bearer " + token : "")
            .post(RequestBody.create(json, JSON))
            .build();
        try (Response resp = http.newCall(req).execute()) {
            return gson.fromJson(resp.body().string(), JsonObject.class);
        }
    }

    private JsonObject put(String path, String json) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + path)
            .addHeader("Authorization", "Bearer " + token)
            .put(RequestBody.create(json, JSON))
            .build();
        try (Response resp = http.newCall(req).execute()) {
            return gson.fromJson(resp.body().string(), JsonObject.class);
        }
    }

    private void delete(String path) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + path)
            .addHeader("Authorization", "Bearer " + token)
            .delete().build();
        http.newCall(req).execute().close();
    }

    private JsonObject getJson(String path) throws IOException {
        Request req = new Request.Builder()
            .url(baseUrl + path)
            .addHeader("Authorization", "Bearer " + token)
            .get().build();
        try (Response resp = http.newCall(req).execute()) {
            return gson.fromJson(resp.body().string(), JsonObject.class);
        }
    }

    private static String encode(String s) {
        return java.net.URLEncoder.encode(s, java.nio.charset.StandardCharsets.UTF_8);
    }

    private static String formatDuration(int totalSeconds) {
        int h = totalSeconds / 3600, m = (totalSeconds % 3600) / 60, s = totalSeconds % 60;
        return String.format("%02d:%02d:%02d", h, m, s);
    }

    @Override public void close() throws IOException { disconnect(); }
}
```

## Usage Examples

```java
try (NCacheClient client = new NCacheClient("http://localhost:5000")) {

    // Connect
    client.connect("MyCache", "localhost", 9800);

    // Store with 1-hour absolute expiry
    client.insert("user:1", Map.of("id", 1, "name", "Alice"), "Absolute", 3600);

    // Retrieve
    JsonElement user = client.get("user:1");
    System.out.println(user);

    // Check existence
    boolean exists = client.contains("user:1");

    // Bulk get
    Map<String, JsonElement> bulk = client.getBulk(new String[]{"user:1", "user:2"});
    bulk.forEach((k, v) -> System.out.println(k + ": " + v));

    // Count items
    long count = client.count();
    System.out.println("Items in cache: " + count);

    // Remove
    client.remove("user:1");
}
```

# Module 4 — Day 1 Exercises: HTTP, Servers, Status Codes & API Contracts

> **Focus:** Conceptual foundations of HTTP servers, network inspection, request anatomy, status-code judgement (Exercise 5), and reading API contracts. No application code required.

---

## Exercise 1: Explaining a Server (Without "Computer" or "Machine")

Think of a server like the kitchen and service counter of a busy restaurant. When you open an app or visit a website, your phone acts like a diner placing an order. That request travels across the internet to an always-on hub sitting in a facility—the server. Its job is to listen around the clock for incoming requests, verify who is asking, fetch the right information or record an action, and send back a response such as a page, a receipt, or an error notice. Without a server, your app would be an empty menu with nobody behind the counter to fulfill requests.

*(103 words — avoids both prohibited words.)*

---

## Exercise 2: Browser Network Tab Inspection

*(Worked example trace from inspecting a typical web application's Network tab in DevTools — you can swap in a live capture from any website you open.)*

| # | Method | Full Path | Status Code | Carried Request Body? |
|---|--------|-----------|-------------|-----------------------|
| 1 | `GET` | `/repos/dotnet/aspnetcore` *(on `api.github.com`)* | `200 OK` | No (`GET` requests retrieve data via URL/headers only) |
| 2 | `POST` | `/api/auth/login` *(AddsEats API / typical login flow)* | `200 OK` | Yes (`{"phoneNumber":"0911111111","password":"******"}`) |
| 3 | `GET` | `/assets/app.a1b2c3.css` | `304 Not Modified` | No (browser sent conditional cache headers, server returned empty body) |

---

## Exercise 3: Request & Response Header Breakdown

Using **Request #2 (`POST /api/auth/login`)** from Exercise 2:

### Four Request Headers
1. **`Host: localhost:5187`** — Tells the server which domain name and port the client intends to reach (required in HTTP/1.1 when multiple services share one IP address).
2. **`Content-Type: application/json`** — Declares the media type of the request body so the server knows to parse the payload as JSON.
3. **`Accept: application/json`** — Tells the server what response format the client expects to receive back.
4. **`User-Agent: Mozilla/5.0 (...)`** — Identifies the browser/client software and operating system initiating the request.

### Four Response Headers
1. **`Content-Type: application/json; charset=utf-8`** — Informs the client that the response payload is UTF-8 encoded JSON so it can deserialize it properly.
2. **`Date: Tue, 01 Dec 2026 14:00:00 GMT`** — Records the UTC timestamp at which the server generated the HTTP response.
3. **`Cache-Control: no-store`** — Instructs browsers and proxies not to store sensitive authentication responses in any cache.
4. **`X-Correlation-Id: c177692d-3ed1-4307-a298-f5df2e70956d`** — Carries a unique request trace ID generated/propagated by the API so client errors can be matched to server logs.

---

## Exercise 4: Hand-Written HTTP Request

Creating an order for **two portions** of **menu item 1** and **one portion** of **menu item 3** at **restaurant 1** in **Bole**:

```http
POST /api/orders HTTP/1.1
Host: api.addiseats.et
Content-Type: application/json
Accept: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.example-token

{
  "restaurantId": 1,
  "customerName": "Abebe Bikila",
  "customerPhone": "+251911223344",
  "deliveryAddress": "Bole, Addis Ababa",
  "items": [
    { "menuItemId": 1, "quantity": 2 },
    { "menuItemId": 3, "quantity": 1 }
  ]
}
```

---

## Exercise 5: HTTP Status Code Judgement

| Outcome | Status Code | One-Line Justification |
|---|---|---|
| **(a)** A list of restaurants is returned | **`200 OK`** | The `GET` request succeeded and the server is returning the requested collection in the response body. |
| **(b)** An order is created | **`201 Created`** | A new order resource was successfully created on the server (ideally accompanied by a `Location` header for the new resource). |
| **(c)** An order is cancelled and nothing is returned | **`204 No Content`** | The cancellation succeeded and the server intentionally returns an empty response body. |
| **(d)** The `qty` field arrives as `"two"` | **`400 Bad Request`** | The client sent an invalid data type (a string where an integer is required) that fails request parsing/validation. |
| **(e)** The auth token has expired | **`401 Unauthorized`** | The client's authentication credentials are no longer valid, so identity cannot be verified and the client must re-authenticate. |
| **(f)** A courier attempts to edit a menu | **`403 Forbidden`** | The courier's identity is known (authenticated), but their role lacks permission to perform the menu-editing action. |
| **(g)** Someone requests order `99999`, which does not exist | **`404 Not Found`** | The request was well-formed and authorized, but no order resource exists with that ID. |
| **(h)** Your code throws an unhandled exception | **`500 Internal Server Error`** | The failure was caused by an unexpected bug or fault inside server-side code rather than invalid client input. |

> **Key Distinction:** `401` means *"I don't know who you are (missing/expired/invalid credentials)"*; `403` means *"I know who you are, and you're not allowed to do this."*

---

## Exercise 6: Public API Contract Analysis (**GitHub REST API**)

### Three Things the Contract Promises
1. **Explicit API Versioning & Auth Scheme:** Passing `Authorization: Bearer <token>` and `X-GitHub-Api-Version: 2022-11-28` guarantees requests are evaluated against a stable, versioned contract, returning `401`/`403` when credentials or scopes are insufficient.
2. **Consistent JSON Schemas & Error Payloads:** Endpoints return `application/json` payloads matching documented shapes, and client/server errors include a structured JSON body with a `message` string (and field-level `errors` when validation fails).
3. **Transparent Rate-Limit Telemetry:** Every response includes `X-RateLimit-Limit`, `X-RateLimit-Remaining`, and `X-RateLimit-Reset` headers (plus `Retry-After` when throttled) so clients can track quota consumption programmatically.

### One Undocumented Detail You Would Want to Know Before Depending on It
* **Exact Secondary Rate-Limit Burst Rules & Eventual-Consistency Lag:** While hourly primary rate limits are documented, GitHub intentionally does not publish the exact per-second concurrency/burst thresholds that trigger **secondary rate limits** (`403`/`429`), nor the exact propagation delay between creating/updating a resource (`POST`/`PATCH`) and seeing it reflected in search or list endpoints (`GET`)—details you must plan around using exponential backoff and idempotent retries.

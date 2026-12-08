using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AddsEats.Api.Tests;

[Collection("api")]
public sealed class ApiIntegrationTests(AddsEatsApiFactory factory)
{
    private const string AdminPhone = "0900000000";
    private const string VerifiedCustomerPhone = "0911111111";
    private const string UnverifiedCustomerPhone = "0922222222";
    private const string SeedPassword = "123456";

    private static int _uniqueSuffix = 1000;

    [Fact]
    public async Task Anonymous_requests_are_rejected()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/restaurants");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_tokens_and_profile()
    {
        var client = factory.CreateClient();

        var response = await PostJsonAsync(client, "/api/auth/login", new
        {
            phoneNumber = VerifiedCustomerPhone,
            password = SeedPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("refreshToken").GetString()));
        Assert.Equal("Customer", body.RootElement.GetProperty("user").GetProperty("role").GetString());
        Assert.True(body.RootElement.GetProperty("user").GetProperty("isVerified").GetBoolean());
    }

    [Fact]
    public async Task Invalid_login_is_rejected()
    {
        var client = factory.CreateClient();

        var response = await PostJsonAsync(client, "/api/auth/login", new
        {
            phoneNumber = VerifiedCustomerPhone,
            password = "wrong-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_refresh_rotation_and_logout_are_enforced()
    {
        var client = factory.CreateClient();
        var (email, phone) = UniqueIdentity();

        var register = await PostJsonAsync(client, "/api/auth/register", new
        {
            fullName = "Integration User",
            email,
            phoneNumber = phone,
            password = "secret123"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        string firstRefresh;
        using (var registered = await ReadJsonAsync(register))
        {
            firstRefresh = registered.RootElement.GetProperty("refreshToken").GetString()!;
        }

        var duplicate = await PostJsonAsync(client, "/api/auth/register", new
        {
            fullName = "Integration User",
            email,
            phoneNumber = phone,
            password = "secret123"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var refresh = await PostJsonAsync(client, "/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

        string secondRefresh;
        using (var refreshed = await ReadJsonAsync(refresh))
        {
            secondRefresh = refreshed.RootElement.GetProperty("refreshToken").GetString()!;
        }
        Assert.NotEqual(firstRefresh, secondRefresh);

        // Reusing the rotated token revokes the whole family.
        var reuse = await PostJsonAsync(client, "/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var logout = await PostJsonAsync(client, "/api/auth/logout", new { refreshToken = secondRefresh });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var afterLogout = await PostJsonAsync(client, "/api/auth/refresh", new { refreshToken = secondRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task Restaurants_are_paginated_and_filterable()
    {
        var client = factory.CreateClient();
        var token = await LoginAsync(client, VerifiedCustomerPhone);

        var page = await GetAsync(client, "/api/restaurants?page=1&pageSize=3", token);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        using (var body = await ReadJsonAsync(page))
        {
            Assert.Equal(12, body.RootElement.GetProperty("totalCount").GetInt32());
            Assert.Equal(3, body.RootElement.GetProperty("items").GetArrayLength());
        }

        var filtered = await GetAsync(client, "/api/restaurants?address=bole", token);
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);

        using (var body = await ReadJsonAsync(filtered))
        {
            foreach (var restaurant in body.RootElement.GetProperty("items").EnumerateArray())
            {
                Assert.Equal("Bole", restaurant.GetProperty("address").GetString());
            }
        }

        var invalidPage = await GetAsync(client, "/api/restaurants?page=0", token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
    }

    [Fact]
    public async Task Multi_item_orders_are_priced_on_the_server_and_owner_scoped()
    {
        var client = factory.CreateClient();
        var customerToken = await LoginAsync(client, VerifiedCustomerPhone);
        var otherToken = await LoginAsync(client, UnverifiedCustomerPhone);
        var adminToken = await LoginAsync(client, AdminPhone);

        var create = await PostJsonAsync(client, "/api/orders", new
        {
            restaurantId = 1,
            customerName = "Integration Buyer",
            customerPhone = VerifiedCustomerPhone,
            deliveryAddress = "Bole, Addis Ababa",
            items = new[]
            {
                new { menuItemId = 1, quantity = 2 },
                new { menuItemId = 3, quantity = 1 }
            }
        }, customerToken);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        int orderId;
        using (var body = await ReadJsonAsync(create))
        {
            orderId = body.RootElement.GetProperty("id").GetInt32();
            Assert.Equal(650m, body.RootElement.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(2, body.RootElement.GetProperty("items").GetArrayLength());
            Assert.Equal("Pending", body.RootElement.GetProperty("status").GetString());
        }

        var otherRead = await GetAsync(client, $"/api/orders/{orderId}", otherToken);
        Assert.Equal(HttpStatusCode.Forbidden, otherRead.StatusCode);

        var ownerRead = await GetAsync(client, $"/api/orders/{orderId}", customerToken);
        Assert.Equal(HttpStatusCode.OK, ownerRead.StatusCode);

        var otherCancel = await PostJsonAsync(client, $"/api/orders/{orderId}/cancel", new { }, otherToken);
        Assert.Equal(HttpStatusCode.Forbidden, otherCancel.StatusCode);

        var customerStatus = await PatchJsonAsync(client, $"/api/orders/{orderId}/status", new { status = "Confirmed" }, customerToken);
        Assert.Equal(HttpStatusCode.Forbidden, customerStatus.StatusCode);

        var confirm = await PatchJsonAsync(client, $"/api/orders/{orderId}/status", new { status = "Confirmed" }, adminToken);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        var invalidTransition = await PatchJsonAsync(client, $"/api/orders/{orderId}/status", new { status = "Delivered" }, adminToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidTransition.StatusCode);

        var cancel = await PostJsonAsync(client, $"/api/orders/{orderId}/cancel", new { }, customerToken);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
    }

    [Fact]
    public async Task Orders_reject_unknown_or_empty_items()
    {
        var client = factory.CreateClient();
        var token = await LoginAsync(client, VerifiedCustomerPhone);

        var empty = await PostJsonAsync(client, "/api/orders", new
        {
            restaurantId = 1,
            customerName = "Integration Buyer",
            customerPhone = VerifiedCustomerPhone,
            deliveryAddress = "Bole",
            items = Array.Empty<object>()
        }, token);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var wrongRestaurant = await PostJsonAsync(client, "/api/orders", new
        {
            restaurantId = 1,
            customerName = "Integration Buyer",
            customerPhone = VerifiedCustomerPhone,
            deliveryAddress = "Bole",
            items = new[] { new { menuItemId = 4, quantity = 1 } }
        }, token);
        Assert.Equal(HttpStatusCode.NotFound, wrongRestaurant.StatusCode);
    }

    [Fact]
    public async Task Restaurant_and_menu_crud_are_admin_only()
    {
        var client = factory.CreateClient();
        var adminToken = await LoginAsync(client, AdminPhone);
        var customerToken = await LoginAsync(client, VerifiedCustomerPhone);

        var forbiddenCreate = await PostJsonAsync(client, "/api/restaurants", new
        {
            name = "Customer Kitchen",
            description = "Should not be created",
            address = "Bole",
            phone = "555-1111",
            isActive = true
        }, customerToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        var createRestaurant = await PostJsonAsync(client, "/api/restaurants", new
        {
            name = "Integration Kitchen",
            description = "Temporary test restaurant",
            address = "Kazanchis",
            phone = "555-0000",
            isActive = true
        }, adminToken);
        Assert.Equal(HttpStatusCode.Created, createRestaurant.StatusCode);

        int restaurantId;
        using (var body = await ReadJsonAsync(createRestaurant))
        {
            restaurantId = body.RootElement.GetProperty("id").GetInt32();
        }

        var updateRestaurant = await PutJsonAsync(client, $"/api/restaurants/{restaurantId}", new
        {
            name = "Integration Kitchen Updated",
            description = "Updated",
            address = "Kazanchis",
            phone = "555-0001",
            isActive = false
        }, adminToken);
        Assert.Equal(HttpStatusCode.OK, updateRestaurant.StatusCode);

        var createMenuItem = await PostJsonAsync(client, "/api/menuitems", new
        {
            restaurantId,
            name = "Integration Dish",
            description = "Temporary test dish",
            price = 99.5m,
            category = "Test",
            isAvailable = true
        }, adminToken);
        Assert.Equal(HttpStatusCode.Created, createMenuItem.StatusCode);

        int menuItemId;
        using (var body = await ReadJsonAsync(createMenuItem))
        {
            menuItemId = body.RootElement.GetProperty("id").GetInt32();
        }

        var duplicate = await PostJsonAsync(client, "/api/menuitems", new
        {
            restaurantId,
            name = "Integration Dish",
            description = "Duplicate",
            price = 10m,
            category = "Test",
            isAvailable = true
        }, adminToken);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var updateMenuItem = await PutJsonAsync(client, $"/api/menuitems/{menuItemId}", new
        {
            name = "Integration Dish Updated",
            description = "Updated",
            price = 109.5m,
            category = "Test",
            isAvailable = true
        }, adminToken);
        Assert.Equal(HttpStatusCode.OK, updateMenuItem.StatusCode);

        var deleteMenuItem = await DeleteAsync(client, $"/api/menuitems/{menuItemId}", adminToken);
        Assert.Equal(HttpStatusCode.NoContent, deleteMenuItem.StatusCode);

        var deletedMenuItem = await GetAsync(client, $"/api/menuitems/{menuItemId}", adminToken);
        Assert.Equal(HttpStatusCode.NotFound, deletedMenuItem.StatusCode);

        var deleteRestaurant = await DeleteAsync(client, $"/api/restaurants/{restaurantId}", adminToken);
        Assert.Equal(HttpStatusCode.NoContent, deleteRestaurant.StatusCode);

        var deletedRestaurant = await GetAsync(client, $"/api/restaurants/{restaurantId}", adminToken);
        Assert.Equal(HttpStatusCode.NotFound, deletedRestaurant.StatusCode);
    }

    [Fact]
    public async Task Menu_items_sort_by_price_numerically()
    {
        var client = factory.CreateClient();
        var adminToken = await LoginAsync(client, AdminPhone);
        var suffix = Interlocked.Increment(ref _uniqueSuffix);

        var createRestaurant = await PostJsonAsync(client, "/api/restaurants", new
        {
            name = $"Price Sort Kitchen {suffix}",
            description = "Temporary price-sort restaurant",
            address = "Bole",
            phone = "555-0100",
            isActive = true
        }, adminToken);
        Assert.Equal(HttpStatusCode.Created, createRestaurant.StatusCode);

        int restaurantId;
        using (var body = await ReadJsonAsync(createRestaurant))
        {
            restaurantId = body.RootElement.GetProperty("id").GetInt32();
        }

        // Prices deliberately chosen so lexicographic ordering would be wrong:
        // as text, "100" < "20.5" < "9.99".
        var prices = new[] { 9.99m, 20.5m, 100m };
        foreach (var price in prices)
        {
            var create = await PostJsonAsync(client, "/api/menuitems", new
            {
                restaurantId,
                name = $"Price Sort Dish {price}",
                description = "Temporary price-sort dish",
                price,
                category = "PriceSort",
                isAvailable = true
            }, adminToken);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        }

        var ascending = await GetAsync(
            client,
            $"/api/menuitems?restaurantId={restaurantId}&sortBy=price&sortDirection=asc&pageSize=100",
            adminToken);
        Assert.Equal(HttpStatusCode.OK, ascending.StatusCode);
        using (var body = await ReadJsonAsync(ascending))
        {
            var returned = body.RootElement.GetProperty("items")
                .EnumerateArray()
                .Select(item => item.GetProperty("price").GetDecimal())
                .ToList();
            Assert.Equal(prices, returned);
        }

        var descending = await GetAsync(
            client,
            $"/api/menuitems?restaurantId={restaurantId}&sortBy=price&sortDirection=desc&pageSize=100",
            adminToken);
        Assert.Equal(HttpStatusCode.OK, descending.StatusCode);
        using (var body = await ReadJsonAsync(descending))
        {
            var returned = body.RootElement.GetProperty("items")
                .EnumerateArray()
                .Select(item => item.GetProperty("price").GetDecimal())
                .ToList();
            Assert.Equal(prices.OrderByDescending(price => price), returned);
        }

        var cleanup = await DeleteAsync(client, $"/api/restaurants/{restaurantId}", adminToken);
        Assert.Equal(HttpStatusCode.NoContent, cleanup.StatusCode);
    }

    [Fact]
    public async Task Uploads_are_listed_fetched_and_deleted_by_their_owner()
    {
        var client = factory.CreateClient();
        var ownerToken = await LoginAsync(client, VerifiedCustomerPhone);
        var otherToken = await LoginAsync(client, UnverifiedCustomerPhone);

        var payload = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 1, 2, 3, 4 };

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(payload);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "integration.jpg");

        using var uploadRequest = new HttpRequestMessage(HttpMethod.Post, "/api/files") { Content = form };
        uploadRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var upload = await client.SendAsync(uploadRequest);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);

        string fileName;
        using (var body = await ReadJsonAsync(upload))
        {
            fileName = body.RootElement.GetProperty("fileName").GetString()!;
        }

        var list = await GetAsync(client, "/api/files?page=1&pageSize=10", ownerToken);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using (var body = await ReadJsonAsync(list))
        {
            var names = body.RootElement.GetProperty("items")
                .EnumerateArray()
                .Select(item => item.GetProperty("fileName").GetString())
                .ToList();
            Assert.Contains(fileName, names);
        }

        var fetch = await GetAsync(client, $"/api/files/{fileName}", ownerToken);
        Assert.Equal(HttpStatusCode.OK, fetch.StatusCode);
        Assert.Equal(payload, await fetch.Content.ReadAsByteArrayAsync());

        var otherDelete = await DeleteAsync(client, $"/api/files/{fileName}", otherToken);
        Assert.Equal(HttpStatusCode.Forbidden, otherDelete.StatusCode);

        var ownerDelete = await DeleteAsync(client, $"/api/files/{fileName}", ownerToken);
        Assert.Equal(HttpStatusCode.NoContent, ownerDelete.StatusCode);
    }

    [Fact]
    public async Task Admin_user_management_requires_the_admin_role()
    {
        var client = factory.CreateClient();
        var adminToken = await LoginAsync(client, AdminPhone);
        var customerToken = await LoginAsync(client, VerifiedCustomerPhone);

        var forbidden = await GetAsync(client, "/api/admin/users", customerToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var allowed = await GetAsync(client, "/api/admin/users?pageSize=100", adminToken);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        int userId;
        using (var body = await ReadJsonAsync(allowed))
        {
            userId = body.RootElement.GetProperty("items")[0].GetProperty("id").GetInt32();
        }

        var verify = await PutJsonAsync(client, $"/api/admin/users/{userId}/verification", new { isVerified = true }, adminToken);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var invalidRole = await PutJsonAsync(client, $"/api/admin/users/{userId}/role", new { role = "Wizard" }, adminToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRole.StatusCode);
    }

    [Fact]
    public async Task Active_restaurants_require_a_verified_customer()
    {
        var client = factory.CreateClient();
        var verifiedToken = await LoginAsync(client, VerifiedCustomerPhone);
        var unverifiedToken = await LoginAsync(client, UnverifiedCustomerPhone);

        var verified = await GetAsync(client, "/api/restaurants/active", verifiedToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);

        var unverified = await GetAsync(client, "/api/restaurants/active", unverifiedToken);
        Assert.Equal(HttpStatusCode.Forbidden, unverified.StatusCode);
    }

    [Fact]
    public async Task Admin_branch_requires_api_key_and_admin_token()
    {
        var client = factory.CreateClient();
        var adminToken = await LoginAsync(client, AdminPhone);
        var customerToken = await LoginAsync(client, VerifiedCustomerPhone);

        using var wrongRole = new HttpRequestMessage(HttpMethod.Get, "/admin");
        wrongRole.Headers.Add("X-Api-Key", "test-admin-key");
        wrongRole.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var wrongRoleResponse = await client.SendAsync(wrongRole);
        Assert.Equal(HttpStatusCode.Forbidden, wrongRoleResponse.StatusCode);

        using var missingKey = new HttpRequestMessage(HttpMethod.Get, "/admin");
        missingKey.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var missingKeyResponse = await client.SendAsync(missingKey);
        Assert.Equal(HttpStatusCode.Unauthorized, missingKeyResponse.StatusCode);

        using var success = new HttpRequestMessage(HttpMethod.Get, "/admin");
        success.Headers.Add("X-Api-Key", "test-admin-key");
        success.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var successResponse = await client.SendAsync(success);
        Assert.Equal(HttpStatusCode.OK, successResponse.StatusCode);
    }

    private static (string Email, string Phone) UniqueIdentity()
    {
        var suffix = Interlocked.Increment(ref _uniqueSuffix);
        return ($"integration{suffix}@example.com", $"0933{suffix:000000}");
    }

    private static async Task<string> LoginAsync(HttpClient client, string phoneNumber)
    {
        var response = await PostJsonAsync(client, "/api/auth/login", new
        {
            phoneNumber,
            password = SeedPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await ReadJsonAsync(response);
        return body.RootElement.GetProperty("accessToken").GetString()!;
    }

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string? token = null) =>
        SendAsync(client, HttpMethod.Get, path, token);

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, string path, string? token = null) =>
        SendAsync(client, HttpMethod.Delete, path, token);

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string path, object body, string? token = null) =>
        SendAsync(client, HttpMethod.Post, path, token, JsonContent.Create(body));

    private static Task<HttpResponseMessage> PutJsonAsync(HttpClient client, string path, object body, string? token = null) =>
        SendAsync(client, HttpMethod.Put, path, token, JsonContent.Create(body));

    private static Task<HttpResponseMessage> PatchJsonAsync(HttpClient client, string path, object body, string? token = null) =>
        SendAsync(client, new HttpMethod("PATCH"), path, token, JsonContent.Create(body));

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? token,
        HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<AddsEatsApiFactory>;

using System.Net;
using System.Net.Http.Json;
using Database;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tests.Blackbox;

/// <summary>
/// Blackbox-тесты: API проверяется только через HTTP-запросы, без обращения
/// к классам и базе данных приложения. Критичные части — аутентификация
/// и управление сотрудниками.
/// </summary>
public class AdminApiBlackboxTests : IDisposable
{
    private readonly LibraryApiFactory _factory = new();
    private readonly HttpClient _anonymous;

    public AdminApiBlackboxTests()
    {
        _anonymous = CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private async Task<HttpClient> LoginAsAdminAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = DbSeeder.DemoAdminEmail, password = DbSeeder.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var response = await _anonymous.PostAsJsonAsync("/api/auth/login",
            new { email = DbSeeder.DemoAdminEmail, password = "не тот пароль" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAdmins_WithoutAuthentication_ReturnsUnauthorized()
    {
        var response = await _anonymous.GetAsync("/api/admins");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmployee_ReturnsCreated_AndEmployeeAppearsInList()
    {
        var admin = await LoginAsAdminAsync();

        var response = await admin.PostAsJsonAsync("/api/admins", new
        {
            firstName = "Новый",
            lastName = "Сотрудник",
            phoneNumber = "+7-900-000-00-99",
            email = "new@test.sus",
            password = DbSeeder.DemoPassword,
            inn = "999999999999",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var list = await admin.GetFromJsonAsync<List<EmployeeDto>>("/api/admins");
        Assert.Contains(list!, e => e.Email == "new@test.sus");
    }

    [Fact]
    public async Task DeleteEmployee_Returns204WithEmptyBody_AndEmployeeDisappearsFromList()
    {
        var admin = await LoginAsAdminAsync();

        var before = await admin.GetFromJsonAsync<List<EmployeeDto>>("/api/admins");
        var victim = before!.Single(e => e.Email == DbSeeder.DemoEmployeeEmail);

        var response = await admin.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/admins")
        {
            Content = JsonContent.Create(new { id = victim.Id }),
        });

        // Регрессия: раньше возвращался 200 с пустым телом, из-за чего фронтенд
        // падал на res.json() и не перерисовывал список сотрудников.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        var after = await admin.GetFromJsonAsync<List<EmployeeDto>>("/api/admins");
        Assert.DoesNotContain(after!, e => e.Id == victim.Id);
        Assert.Contains(after!, e => e.Email == DbSeeder.DemoAdminEmail);
    }

    private sealed record EmployeeDto(uint Id, string Email);
}

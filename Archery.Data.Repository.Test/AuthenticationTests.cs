using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Data.EF.Extensions;
using Archery.Domain.Model.Authentication;
using Archery.Web.API.Controllers;
using Archery.Web.API.Extensions;
using Archery.Web.API.Utils;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Archery.Data.Repository.Test;

public sealed class AuthenticationTests
{
    #region Public Methods

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/login")]
    public async Task AnonymousWrite_RequiresAntiforgeryToken(string path)
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        using var response = await browser.SendAsync(HttpMethod.Post, path,
            new RegisterRequest { Email = "archer@example.com", Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = app.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Fact]
    public async Task Authentication_RejectsRequestsAboveRateLimit()
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var response = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
                new LoginRequest { Email = "unknown@example.com", Password = "WrongPassword!42" }, token);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limited = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = "archer@example.com", Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" }, token);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task Login_ExistingUserWithoutNamesCanStillSignIn()
    {
        await using var app = await CreateApplicationAsync();
        using (var scope = app.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var result = await manager.CreateAsync(new ApplicationUser
            {
                UserName = "archer@example.com",
                Email = "archer@example.com"
            }, "StrongPassword!42");
            Assert.True(result.Succeeded);
        }

        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        using var login = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = "archer@example.com", Password = "StrongPassword!42" }, token);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var user = await login.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Null(user.FirstName);
        Assert.Null(user.LastName);
        using var currentUser = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, currentUser.StatusCode);
        Assert.Equal(user, await currentUser.Content.ReadFromJsonAsync<UserResponse>());
    }

    [Fact]
    public async Task Login_LocksAccountAfterFiveFailures_AndDoesNotDiscloseAccountExistence()
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        const string email = "archer@example.com";
        using var registration = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = email, Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" }, token);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var unknown = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = "unknown@example.com", Password = "WrongPassword!42" }, token);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        var unknownProblem = await unknown.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.NotNull(unknownProblem);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
                new LoginRequest { Email = email, Password = "WrongPassword!42" }, token);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
            var problem = await failed.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
            Assert.NotNull(problem);
            Assert.Equal(unknownProblem.Detail, problem.Detail);
        }

        using var locked = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = email, Password = "StrongPassword!42" }, token);
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        using var currentUser = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, currentUser.StatusCode);
        using var scope = app.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await manager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await manager.IsLockedOutAsync(user));
    }

    [Fact]
    public async Task Logout_RejectsMissingAndPreLoginAntiforgeryTokens()
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var anonymousToken = await browser.GetTokenAsync();
        using var registration = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = "archer@example.com", Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" }, anonymousToken);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        using var login = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = "archer@example.com", Password = "StrongPassword!42" }, anonymousToken);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var missing = await browser.SendAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var stale = await browser.SendAsync(HttpMethod.Post, "/api/auth/logout", csrfToken: anonymousToken);
        Assert.Equal(HttpStatusCode.BadRequest, stale.StatusCode);
        using var stillLoggedIn = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, stillLoggedIn.StatusCode);
    }

    [Fact]
    public async Task OpenApi_ExposesAntiforgeryHeaderForAuthenticationWrites()
    {
        await using var app = await CreateApplicationAsync();
        using var client = app.GetTestClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths");

        foreach (var path in new[] { "/api/auth/register", "/api/auth/login", "/api/auth/logout" })
        {
            var parameters = paths.GetProperty(path).GetProperty("post").GetProperty("parameters");
            var header = Assert.Single(parameters.EnumerateArray(), parameter =>
                parameter.GetProperty("name").GetString() == "X-XSRF-TOKEN");
            Assert.Equal("header", header.GetProperty("in").GetString());
            Assert.True(header.GetProperty("required").GetBoolean());
            Assert.Equal("string", header.GetProperty("schema").GetProperty("type").GetString());
        }

        Assert.False(paths.GetProperty("/api/auth/csrf").GetProperty("get").TryGetProperty("parameters", out _));
    }

    [Fact]
    public async Task Register_RejectsDuplicateEmailIgnoringCase()
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        using var first = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = "archer@example.com", Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" }, token);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var duplicate = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = "ARCHER@example.com", Password = "StrongPassword!42", FirstName = "Robin", LastName = "Archer" }, token);

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        using var scope = app.Services.CreateScope();
        Assert.Single(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Theory]
    [InlineData("not-an-email", "StrongPassword!42")]
    [InlineData("archer@example.com", "short")]
    [InlineData("archer@example.com", "longbutonlylowercase")]
    public async Task Register_RejectsInvalidInput(string email, string password)
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();

        using var response = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = email, Password = password, FirstName = "Robin", LastName = "Archer" }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("errors", await response.Content.ReadAsStringAsync());
        using var scope = app.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Theory]
    [InlineData(null, "Archer", "FirstName")]
    [InlineData("", "Archer", "FirstName")]
    [InlineData("   ", "Archer", "FirstName")]
    [InlineData("Robin", null, "LastName")]
    [InlineData("Robin", "", "LastName")]
    [InlineData("Robin", "   ", "LastName")]
    public async Task Register_RejectsMissingOrBlankNames(string? firstName, string? lastName, string expectedField)
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        using var response = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new { Email = "archer@example.com", Password = "StrongPassword!42", FirstName = firstName, LastName = lastName }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(expectedField, out _));
        using var scope = app.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Register_RejectsNamesLongerThan45Characters(bool firstNameTooLong)
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        using var response = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest
            {
                Email = "archer@example.com",
                Password = "StrongPassword!42",
                FirstName = firstNameTooLong ? new string('a', 46) : "Robin",
                LastName = firstNameTooLong ? "Archer" : new string('a', 46)
            }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(firstNameTooLong ? "FirstName" : "LastName", out _));
        using var scope = app.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Register_RejectsOmittedNames(bool omitFirstName)
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        var token = await browser.GetTokenAsync();
        var body = new Dictionary<string, string>
        {
            ["email"] = "archer@example.com",
            ["password"] = "StrongPassword!42",
            [omitFirstName ? "lastName" : "firstName"] = "Archer"
        };
        using var response = await browser.SendAsync(HttpMethod.Post, "/api/auth/register", body, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = app.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<ArcheryContext>().Users.ToListAsync());
    }

    [Fact]
    public async Task RegisterLoginAndLogout_PersistsHashAndUsesSecureSessionCookie()
    {
        await using var app = await CreateApplicationAsync();
        using var browser = new TestBrowser(app.GetTestClient());
        const string email = "archer@example.com";
        const string password = "StrongPassword!42";

        using var anonymous = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Null(anonymous.Headers.Location);

        var token = await browser.GetTokenAsync();
        using var registration = await browser.SendAsync(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest { Email = email, Password = password, FirstName = "  Robin  ", LastName = "  Archer  " }, token);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registered = await registration.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(registered);
        Assert.True(registered.Id > 0);
        Assert.Equal(email, registered.Email);
        Assert.Equal("Robin", registered.FirstName);
        Assert.Equal("Archer", registered.LastName);
        Assert.DoesNotContain("password", await registration.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        using (var scope = app.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await manager.FindByEmailAsync(email);
            Assert.NotNull(user);
            Assert.Equal(registered.Id, user.Id);
            Assert.Equal("Robin", user.FirstName);
            Assert.Equal("Archer", user.LastName);
            Assert.NotNull(user.PasswordHash);
            Assert.NotEqual(password, user.PasswordHash);
            Assert.True(await manager.CheckPasswordAsync(user, password));
        }

        using var login = await browser.SendAsync(HttpMethod.Post, "/api/auth/login",
            new LoginRequest { Email = email.ToUpperInvariant(), Password = password }, token);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(registered, await login.Content.ReadFromJsonAsync<UserResponse>());
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-Archery.Auth="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", cookie, StringComparison.OrdinalIgnoreCase);

        using var currentUser = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, currentUser.StatusCode);
        Assert.Equal(registered, await currentUser.Content.ReadFromJsonAsync<UserResponse>());

        token = await browser.GetTokenAsync();
        using var logout = await browser.SendAsync(HttpMethod.Post, "/api/auth/logout", csrfToken: token);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var afterLogout = await browser.SendAsync(HttpMethod.Get, "/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    #endregion

    #region Private Methods

    private static async Task<WebApplication> CreateApplicationAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseTestServer();
        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<ArcheryContext>(options => options.UseInMemoryDatabase(databaseName));
        builder.Services.AddArcheryIdentity().AddSignInManager();
        builder.Services.AddArcheryAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddArcheryOpenApi();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapOpenApi();
        app.MapControllers();
        await app.StartAsync();
        return app;
    }

    #endregion

    #region Private Classes

    private sealed class TestBrowser : IDisposable
    {
        #region Private Members

        private readonly HttpClient client;
        private readonly CookieContainer cookies = new();

        #endregion

        #region Public Instantiation

        public TestBrowser(HttpClient client)
        {
            this.client = client;
            client.BaseAddress = new Uri("https://localhost");
        }

        #endregion

        #region Public Methods

        public void Dispose() => client.Dispose();

        public async Task<string> GetTokenAsync()
        {
            using var response = await SendAsync(HttpMethod.Get, "/api/auth/csrf");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var token = await response.Content.ReadFromJsonAsync<AntiforgeryTokenResponse>();
            Assert.NotNull(token);
            Assert.False(string.IsNullOrWhiteSpace(token.RequestToken));
            return token.RequestToken;
        }

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, string? csrfToken = null)
        {
            var uri = new Uri(client.BaseAddress!, path);
            using var request = new HttpRequestMessage(method, uri);
            var cookieHeader = cookies.GetCookieHeader(uri);
            if (cookieHeader.Length > 0)
            {
                request.Headers.Add("Cookie", cookieHeader);
            }

            if (csrfToken is not null)
            {
                request.Headers.Add("X-XSRF-TOKEN", csrfToken);
            }

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            var response = await client.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var value in values)
                {
                    cookies.SetCookies(uri, value);
                }
            }

            return response;
        }

        #endregion
    }

    #endregion
}
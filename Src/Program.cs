using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Schemas;
using Security;
using Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLibraryServices();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "it_top_library_auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);

        options.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                ctx.Response.ContentType = "application/problem+json";
                return ctx.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = 401,
                        Title = "Unauthorized",
                        Detail = "Authentication is required.",
                        Instance = ctx.Request.Path
                    });
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                ctx.Response.ContentType = "application/problem+json";
                return ctx.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = 403,
                    Title = "Forbidden",
                    Detail = "You do not have permission to perform this action.",
                    Instance = ctx.Request.Path
                });
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ClientOnly", p => p.RequireRole("Client"))
    .AddPolicy("StaffOnly", p => p.RequireRole("Employee", "Admin"))
    .AddPolicy("AdminOnly", p => p.RequireRole("Admin"))
    .AddPolicy("Authenticated", p => p.RequireAuthenticatedUser());

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

var app = builder.Build();

app.UseMiddleware<Middleware.ExceptionHandlingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/", () => Results.Text("it-top-library API is running.", "text/plain"));

app.MapPost("/api/auth/login", async (LoginDto dto, HttpContext http, IAuthService auth) =>
{
    var result = await auth.LoginAsync(dto);
    if (result is null)
    {
        return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                               title: "Invalid credentials",
                               detail: "Email or password is incorrect.");
    }

    var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, result.Id.ToString()),
                                   new(ClaimTypes.Name, result.Email),
                                   new(ClaimTypes.Role, result.Role ?? "Client"),
                                   new(ClaimsPrincipalExtensions.ActorTypeClaim, result.ActorType),
                                   new(ClaimsPrincipalExtensions.FirstNameClaim, result.FirstName),
                                   new(ClaimsPrincipalExtensions.LastNameClaim, result.LastName) };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await http.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme, principal,
        new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

    return Results.Ok(new MeDto(result.Id, result.ActorType, result.Email, result.FirstName,
                                result.LastName, result.Role));
});

app.MapPost("/api/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
});

app.MapGet("/api/auth/me", (ClaimsPrincipal user) =>
{
    if (user.Identity?.IsAuthenticated != true)
    {
        return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                               title: "Unauthorized", detail: "Authentication is required.");
    }

    if (!user.TryGetUserId(out var id))
    {
        return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                               title: "Unauthorized", detail: "Invalid principal.");
    }

    return Results.Ok(
        new MeDto(id, user.GetActorType() ?? "unknown",
                  user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                  user.FindFirstValue(ClaimsPrincipalExtensions.FirstNameClaim) ?? string.Empty,
                  user.FindFirstValue(ClaimsPrincipalExtensions.LastNameClaim) ?? string.Empty,
                  user.GetRole()));
}).RequireAuthorization("Authenticated");

app.Run();

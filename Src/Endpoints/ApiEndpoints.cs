using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Models;
using Schemas;
using Security;
using Services;

namespace Endpoints;

public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app)
    {
        MapAuth(app);
        MapBooks(app);
        MapClients(app);
        MapRequests(app);
        MapLoans(app);
        MapAdmins(app);
    }

    private static void MapAuth(WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginDto dto, HttpContext http, IAuthService auth,
                                              IAuditService audit) =>
        {
            var result = await auth.LoginAsync(dto);
            if (result is null)
                return Results.Problem(statusCode: 401, title: "Invalid credentials",
                                       detail: "Email or password is incorrect.");

            var claims = new List<Claim> {
                new(ClaimTypes.NameIdentifier, result.Id.ToString()),
                new(ClaimTypes.Name, result.Email),
                new(ClaimTypes.Role, result.Role ?? "Client"),
                new(ClaimsPrincipalExtensions.ActorTypeClaim, result.ActorType),
                new(ClaimsPrincipalExtensions.FirstNameClaim, result.FirstName),
                new(ClaimsPrincipalExtensions.LastNameClaim, result.LastName),
            };
            var identity =
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                                   new ClaimsPrincipal(identity),
                                   new AuthenticationProperties
                                   {
                                       IsPersistent = true,
                                       ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),
                                   });

            await audit.LogAsync(result.ActorType, result.Id, "login", "Auth", result.Id,
                                 result.Email);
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
            var id = user.GetUserId();
            return Results.Ok(new MeDto(
                id, user.GetActorType() ?? "unknown", user.FindFirstValue(ClaimTypes.Name) ?? "",
                user.FindFirstValue(ClaimsPrincipalExtensions.FirstNameClaim) ?? "",
                user.FindFirstValue(ClaimsPrincipalExtensions.LastNameClaim) ?? "",
                user.GetRole()));
        }).RequireAuthorization("Authenticated");
    }

    private static void MapBooks(WebApplication app)
    {
        app.MapGet("/api/books", async (string? search, uint? genreId, uint? authorId,
                                        bool? availableOnly, string? sortBy, string? sortDir,
                                        IBookService books) =>
            Results.Ok(await books.GetAllAsync(search, genreId, authorId, availableOnly == true,
                                               sortBy, sortDir)));

        app.MapGet("/api/books/{id:int}", async (uint id, IBookService books) =>
        {
            var book = await books.GetByIdAsync(id);
            return book is null ? NotFound("Book not found.") : Results.Ok(book);
        });

        app.MapGet("/api/genres",
                   async (IBookService books) => Results.Ok(await books.GetGenresAsync()));

        app.MapGet("/api/authors",
                   async (IBookService books) => Results.Ok(await books.GetAuthorsAsync()));

        app.MapPost("/api/books",
                    async (BookWriteDto dto, ClaimsPrincipal user, IBookService books,
                           IAuditService audit) =>
                    {
                        var book = await books.CreateAsync(dto);
                        await audit.LogAsync("employee", user.GetUserId(), "book_create", "Book",
                                             book.Id, book.Title);
                        return Results.Created($"/api/books/{book.Id}", book);
                    })
            .RequireAuthorization("AdminOnly");

        app.MapPut("/api/books/{id:int}",
                   async (uint id, BookWriteDto dto, ClaimsPrincipal user, IBookService books,
                          IAuditService audit) =>
                   {
                       var book = await books.UpdateAsync(id, dto);
                       if (book is null)
                           return NotFound("Book not found.");

                       await audit.LogAsync("employee", user.GetUserId(), "book_update", "Book",
                                            book.Id, book.Title);
                       return Results.Ok(book);
                   })
            .RequireAuthorization("AdminOnly");

        app.MapDelete(
               "/api/books/{id:int}",
               async (uint id, ClaimsPrincipal user, IBookService books, IAuditService audit) =>
               {
                   if (!await books.DeleteAsync(id))
                       return NotFound("Book not found.");

                   await audit.LogAsync("employee", user.GetUserId(), "book_delete", "Book", id,
                                        "");
                   return Results.NoContent();
               })
            .RequireAuthorization("AdminOnly");
    }

    private static void MapClients(WebApplication app)
    {
        app.MapGet("/api/clients",
                   async (IClientService clients) => Results.Ok(await clients.GetAllAsync()))
            .RequireAuthorization("StaffOnly");

        app.MapGet("/api/clients/{id:int}", async (uint id, IClientService clients) =>
        {
            var client = await clients.GetByIdAsync(id);
            return client is null ? NotFound("Client not found.") : Results.Ok(client);
        }).RequireAuthorization("StaffOnly");
    }
    private static void MapAdmins(WebApplication app)
    {
        app.MapGet("/api/admins", async (IAdminService admins) =>
            Results.Ok(await admins.GetAllAsync())).RequireAuthorization("AdminOnly");

        app.MapPost("/api/admins", async (CreateEmployeeDTO dto, ClaimsPrincipal user,
                                          IAdminService admins, IAuditService audit) =>
        {
            var employee = await admins.CreateEmployee(dto);
            await audit.LogAsync("employee", user.GetUserId(), "employee_create", "Employee",
                                 employee.Id, employee.Email);
            return Results.Created($"/api/admins/{employee.Id}", employee);
        }).RequireAuthorization("AdminOnly");

        app.MapDelete("/api/admins", async ([FromBody] DeleteEmployeeDTO dto, ClaimsPrincipal user,
                                            IAdminService admins, IAuditService audit) =>
        {
            await admins.DeleteEmployee(dto.Id);
            await audit.LogAsync("employee", user.GetUserId(), "employee_delete", "Employee",
                                 dto.Id);
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");
    }
    private static void MapRequests(WebApplication app)
    {
        app.MapPost("/api/requests",
                    async (BookRequestCreateDto dto, ClaimsPrincipal user,
                           IBookRequestService requests) =>
                    {
                        var request = await requests.CreateAsync(user.GetUserId(), dto);
                        return Results.Created("/api/requests/mine", request);
                    })
            .RequireAuthorization("ClientOnly");

        app.MapGet("/api/requests/mine",
                   async (ClaimsPrincipal user, IBookRequestService requests) =>
                       Results.Ok(await requests.GetByClientAsync(user.GetUserId())))
            .RequireAuthorization("ClientOnly");

        app.MapPost("/api/requests/{id:int}/cancel",
                    async (uint id, ClaimsPrincipal user, IBookRequestService requests) =>
                    {
                        var request = await requests.CancelAsync(id, user.GetUserId());
                        return request is null ? NotFound("Request not found or it is not yours.")
                                               : Results.Ok(request);
                    })
            .RequireAuthorization("ClientOnly");

        app.MapGet("/api/requests", async (RequestStatus? status, IBookRequestService requests) =>
            Results.Ok(await requests.GetAllAsync(status))).RequireAuthorization("StaffOnly");

        app.MapPost(
               "/api/requests/{id:int}/approve",
               (uint id, ClaimsPrincipal user, IBookRequestService requests, IAuditService audit) =>
                   SetRequestStatus(id, user, RequestStatus.Approved, requests, audit))
            .RequireAuthorization("StaffOnly");

        app.MapPost(
               "/api/requests/{id:int}/reject",
               (uint id, ClaimsPrincipal user, IBookRequestService requests, IAuditService audit) =>
                   SetRequestStatus(id, user, RequestStatus.Rejected, requests, audit))
            .RequireAuthorization("StaffOnly");
    }

    private static async Task<IResult> SetRequestStatus(uint id, ClaimsPrincipal user,
                                                        RequestStatus status,
                                                        IBookRequestService requests,
                                                        IAuditService audit)
    {
        var employeeId = user.GetUserId();
        var request = status == RequestStatus.Approved ? await requests.ApproveAsync(id, employeeId)
                                                       : await requests.RejectAsync(id);
        if (request is null)
            return NotFound("Request not found.");

        var action = status == RequestStatus.Approved ? "approve_request" : "reject_request";
        await audit.LogAsync("employee", employeeId, action, "BookRequest", id,
                             $"{request.BookTitle} x{request.Quantity} -> {request.ClientName}");
        return Results.Ok(request);
    }

    private static void MapLoans(WebApplication app)
    {
        app.MapGet("/api/loans/active",
                   async (IBookLoanService loans) => Results.Ok(await loans.GetAllActiveAsync()))
            .RequireAuthorization("StaffOnly");

        app.MapGet("/api/loans", async (uint? clientId, bool? active, IBookLoanService loans) =>
            clientId is uint id
                ? Results.Ok(await loans.GetByClientAsync(id, active ?? true))
                : Results.Ok(await loans.GetAllActiveAsync())).RequireAuthorization("StaffOnly");

        app.MapGet("/api/loans/mine",
                   async (ClaimsPrincipal user, IBookLoanService loans) =>
                       Results.Ok(await loans.GetByClientAsync(user.GetUserId(), onlyActive: true)))
            .RequireAuthorization("ClientOnly");

        app.MapPost("/api/loans/{id:int}/return",
                    async (uint id, ClaimsPrincipal user, IBookLoanService loans,
                           IAuditService audit) =>
                    {
                        var loan = await loans.ReturnAsync(id);
                        if (loan is null)
                            return NotFound("Loan not found.");

                        await audit.LogAsync("employee", user.GetUserId(), "return_loan",
                                             "BookLoan", id, loan.BookTitle);
                        return Results.Ok(loan);
                    })
            .RequireAuthorization("StaffOnly");
    }

    private static IResult NotFound(string detail) => Results.Problem(
        statusCode: StatusCodes.Status404NotFound, title: "Not found", detail: detail);
}

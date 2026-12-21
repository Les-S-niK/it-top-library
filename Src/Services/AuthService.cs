using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;
using Security;

namespace Services;

public interface IAuthService
{
    Task<AuthResult?> LoginAsync(LoginDto dto);
}

public record AuthResult(uint Id, string ActorType, string Email, string FirstName, string LastName,
                         string? Role);

public class AuthService(LibraryContext db) : IAuthService
{
    public async Task<AuthResult?> LoginAsync(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password))
            return null;

        var email = dto.Email.Trim().ToLowerInvariant();

        var employee =
            await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Email.ToLower() == email);

        if (employee is not null && PasswordHasher.Verify(dto.Password, employee.HashedPassword))
        {
            var role = employee.Role == EmployeeRole.Admin ? "Admin" : "Employee";
            return new AuthResult(employee.Id, "employee", employee.Email, employee.FirstName,
                                  employee.LastName, role);
        }

        var client =
            await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Email.ToLower() == email);

        if (client is not null && PasswordHasher.Verify(dto.Password, client.HashedPassword))
        {
            return new AuthResult(client.Id, "client", client.Email, client.FirstName,
                                  client.LastName, "Client");
        }

        return null;
    }
}

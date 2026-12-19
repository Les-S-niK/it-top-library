using Database;
using Microsoft.EntityFrameworkCore;
using Schemas;

namespace Services;

public interface IClientService
{
    Task<List<ClientDto>> GetAllAsync();
    Task<ClientDto?> GetByIdAsync(uint id);
}

public class ClientService(LibraryContext db) : IClientService
{
    public async Task<List<ClientDto>> GetAllAsync() =>
        await db.Clients.AsNoTracking()
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Select(c => new ClientDto(c.Id, c.FirstName, c.LastName, c.PhoneNumber, c.Email))
            .ToListAsync();

    public async Task<ClientDto?> GetByIdAsync(uint id) =>
        await db.Clients.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ClientDto(c.Id, c.FirstName, c.LastName, c.PhoneNumber, c.Email))
            .FirstOrDefaultAsync();
}

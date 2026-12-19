using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;

namespace Services;

public interface IBookRequestService
{
    Task<List<BookRequestDto>> GetAllAsync(RequestStatus? status = null);
    Task<List<BookRequestDto>> GetByClientAsync(uint clientId);
    Task<BookRequestDto> CreateAsync(uint clientId, BookRequestCreateDto dto);
    Task<BookRequestDto?> ApproveAsync(uint requestId, uint employeeId);
    Task<BookRequestDto?> RejectAsync(uint requestId);
    Task<BookRequestDto?> CancelAsync(uint requestId, uint clientId);
}

public class BookRequestService(LibraryContext db) : IBookRequestService
{
    public async Task<List<BookRequestDto>> GetAllAsync(RequestStatus? status = null)
    {
        var q = db.BookRequests.AsQueryable();
        if (status.HasValue)
            q = q.Where(r => r.Status == status.Value);
        return await Project(q.OrderByDescending(r => r.CreatedAt)).ToListAsync();
    }

    public async Task<List<BookRequestDto>> GetByClientAsync(uint clientId) =>
        await Project(
            db.BookRequests.Where(r => r.ClientId == clientId).OrderByDescending(r => r.CreatedAt))
            .ToListAsync();

    public async Task<BookRequestDto> CreateAsync(uint clientId, BookRequestCreateDto dto)
    {
        if (dto.Quantity == 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == dto.BookId) ??
                   throw new InvalidOperationException("Book not found.");
        if (book.Quantity < dto.Quantity)
            throw new InvalidOperationException("Not enough books in stock.");

        var request = new BookRequests
        {
            ClientId = clientId,
            BookId = dto.BookId,
            Quantity = dto.Quantity,
            Status = RequestStatus.Pending,
        };

        var clientExists = await db.Clients.AnyAsync(c => c.Id == clientId);
        if (!clientExists)
            throw new InvalidOperationException("Client not found.");

        db.BookRequests.Add(request);
        await db.SaveChangesAsync();
        return await Project(db.BookRequests.Where(r => r.Id == request.Id)).FirstAsync();
    }

    public async Task<BookRequestDto?> ApproveAsync(uint requestId, uint employeeId)
    {
        var request =
            await db.BookRequests.Include(r => r.Book).FirstOrDefaultAsync(r => r.Id == requestId);
        if (request is null)
            return null;
        if (request.Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be approved.");
        if (request.Book.Quantity < request.Quantity)
            throw new InvalidOperationException("Not enough books in stock.");

        request.Status = RequestStatus.Approved;
        request.Book.Quantity -= request.Quantity;

        db.BookLoans.Add(new BookLoans
        {
            ClientId = request.ClientId,
            BookId = request.BookId,
            EmployeeId = employeeId,
            Quantity = request.Quantity,
        });

        await db.SaveChangesAsync();
        return await Project(db.BookRequests.Where(r => r.Id == requestId)).FirstAsync();
    }

    public async Task<BookRequestDto?> RejectAsync(uint requestId)
    {
        var request = await db.BookRequests.FirstOrDefaultAsync(r => r.Id == requestId);
        if (request is null)
            return null;
        if (request.Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be rejected.");

        request.Status = RequestStatus.Rejected;
        await db.SaveChangesAsync();
        return await Project(db.BookRequests.Where(r => r.Id == requestId)).FirstAsync();
    }

    public async Task<BookRequestDto?> CancelAsync(uint requestId, uint clientId)
    {
        var request = await db.BookRequests.FirstOrDefaultAsync(r => r.Id == requestId &&
                                                                     r.ClientId == clientId);
        if (request is null)
            return null;
        if (request.Status != RequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be cancelled.");

        request.Status = RequestStatus.Cancelled;
        await db.SaveChangesAsync();
        return await Project(db.BookRequests.Where(r => r.Id == requestId)).FirstAsync();
    }

    private static IQueryable<BookRequestDto> Project(IQueryable<BookRequests> q) => q.Select(
        r => new BookRequestDto(r.Id, r.ClientId, r.Client.FirstName + " " + r.Client.LastName,
                                r.BookId, r.Book.Title, r.Quantity, r.Status, r.CreatedAt));
}

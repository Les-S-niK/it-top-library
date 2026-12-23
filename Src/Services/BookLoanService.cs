using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;

namespace Services;

public interface IBookLoanService
{
    Task<List<BookLoanDto>> GetAllActiveAsync();
    Task<List<BookLoanDto>> GetByClientAsync(uint clientId, bool onlyActive = false);
    Task<BookLoanDto?> ReturnAsync(uint loanId);
}

public class BookLoanService(LibraryContext db) : IBookLoanService
{
    public async Task<List<BookLoanDto>> GetAllActiveAsync() =>
        await Project(db.BookLoans.Where(l => l.ReturnedAt == null).OrderBy(l => l.IssuedAt))
            .ToListAsync();

    public async Task<List<BookLoanDto>> GetByClientAsync(uint clientId, bool onlyActive = false)
    {
        var q = db.BookLoans.Where(l => l.ClientId == clientId);
        if (onlyActive)
            q = q.Where(l => l.ReturnedAt == null);
        return await Project(q.OrderByDescending(l => l.IssuedAt)).ToListAsync();
    }

    public async Task<BookLoanDto?> ReturnAsync(uint loanId)
    {
        var loan = await db.BookLoans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == loanId);
        if (loan is null)
            return null;
        if (loan.ReturnedAt is not null)
            throw new InvalidOperationException("This copy has already been returned.");

        var bookRequest = await db.BookRequests.FirstOrDefaultAsync(
            req => req.BookId == loan.BookId && req.ClientId == req.ClientId);
        if (bookRequest is null)
        {
            return null;
        }

        loan.ReturnedAt = DateTime.UtcNow;
        loan.Book.Quantity += loan.Quantity;
        bookRequest.Status = Models.RequestStatus.Returned;
        await db.SaveChangesAsync();

        return await Project(db.BookLoans.Where(l => l.Id == loanId)).FirstOrDefaultAsync();
    }

    private static IQueryable<BookLoanDto> Project(IQueryable<BookLoans> q) => q.Select(
        l => new BookLoanDto(l.Id, l.ClientId, l.Client.FirstName + " " + l.Client.LastName,
                             l.BookId, l.Book.Title, l.Quantity, l.EmployeeId,
                             l.Employee.FirstName + " " + l.Employee.LastName, l.IssuedAt,
                             l.ReturnedAt));
}

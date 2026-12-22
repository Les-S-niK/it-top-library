using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;

namespace Services;

public interface IBookService
{
    Task<List<BookDto>> GetAllAsync(string? search = null, uint? genreId = null,
                                    uint? authorId = null, bool availableOnly = false,
                                    string? sortBy = null, string? sortDir = null);
    Task<BookDto?> GetByIdAsync(uint id);
    Task<BookDto> CreateAsync(BookWriteDto dto);
    Task<BookDto?> UpdateAsync(uint id, BookWriteDto dto);
    Task<bool> DeleteAsync(uint id);
    Task<List<GenreDto>> GetGenresAsync();
    Task<List<AuthorDto>> GetAuthorsAsync();
}

public class BookService(LibraryContext db) : IBookService
{
    public async Task<List<BookDto>> GetAllAsync(string? search = null, uint? genreId = null,
                                                 uint? authorId = null, bool availableOnly = false,
                                                 string? sortBy = null, string? sortDir = null)
    {
        var q = db.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(b => EF.Functions.ILike(b.Title, $"%{search.Trim()}%"));
        if (genreId.HasValue)
            q = q.Where(b => b.GenreId == genreId.Value);
        if (authorId.HasValue)
            q = q.Where(b => b.AuthorId == authorId.Value);
        if (availableOnly)
            q = q.Where(b => b.Quantity > 0);

        var desc = sortDir == "desc";
        if (sortBy == "author")
            q = desc
                ? q.OrderByDescending(b => b.Author.LastName).ThenByDescending(b => b.Author.FirstName)
                : q.OrderBy(b => b.Author.LastName).ThenBy(b => b.Author.FirstName);
        else if (sortBy == "quantity")
            q = desc ? q.OrderByDescending(b => b.Quantity) : q.OrderBy(b => b.Quantity);
        else
            q = desc ? q.OrderByDescending(b => b.Title) : q.OrderBy(b => b.Title);

        return await Project(q).ToListAsync();
    }

    public async Task<BookDto?> GetByIdAsync(uint id) =>
        await Project(db.Books.Where(b => b.Id == id)).FirstOrDefaultAsync();

    public async Task<BookDto> CreateAsync(BookWriteDto dto)
    {
        await ValidateAsync(dto);
        var book = new Books
        {
            Title = dto.Title.Trim(),
            Quantity = dto.Quantity,
            GenreId = dto.GenreId,
            AuthorId = dto.AuthorId,
        };
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return (await GetByIdAsync(book.Id))!;
    }

    public async Task<BookDto?> UpdateAsync(uint id, BookWriteDto dto)
    {
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
            return null;

        await ValidateAsync(dto);
        book.Title = dto.Title.Trim();
        book.Quantity = dto.Quantity;
        book.GenreId = dto.GenreId;
        book.AuthorId = dto.AuthorId;
        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(uint id)
    {
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null)
            return false;

        var hasActiveLoans = await db.BookLoans.AnyAsync(l => l.BookId == id && l.ReturnedAt == null);
        if (hasActiveLoans)
            throw new InvalidOperationException(
                "Cannot delete the book: there are copies on hand. Confirm their return first.");

        db.Books.Remove(book);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<GenreDto>> GetGenresAsync() =>
        await db.Genres.AsNoTracking()
            .OrderBy(g => g.Title)
            .Select(g => new GenreDto(g.Id, g.Title))
            .ToListAsync();

    public async Task<List<AuthorDto>> GetAuthorsAsync() =>
        await db.Authors.AsNoTracking()
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .Select(a => new AuthorDto(a.Id, a.FirstName, a.LastName))
            .ToListAsync();

    private async Task ValidateAsync(BookWriteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            throw new ArgumentException("Book title is required.");
        if (!await db.Genres.AnyAsync(g => g.Id == dto.GenreId))
            throw new ArgumentException("Genre not found.");
        if (!await db.Authors.AnyAsync(a => a.Id == dto.AuthorId))
            throw new ArgumentException("Author not found.");
    }

    private static IQueryable<BookDto> Project(IQueryable<Books> q) =>
        q.Select(b => new BookDto(b.Id, b.Title, b.Quantity, b.GenreId, b.Genre.Title, b.AuthorId,
                                  b.Author.FirstName + " " + b.Author.LastName));
}

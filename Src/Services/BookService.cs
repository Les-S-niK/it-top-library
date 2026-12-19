using Database;
using Microsoft.EntityFrameworkCore;
using Models;
using Schemas;

namespace Services;

public interface IBookService
{
    Task<List<BookDto>> GetAllAsync(string? search = null);
    Task<List<BookDto>> GetAvailableAsync();
    Task<BookDto?> GetByIdAsync(uint id);
    Task<BookDto> CreateAsync(BookWriteDto dto);
    Task<BookDto?> UpdateAsync(uint id, BookWriteDto dto);
    Task<bool> DeleteAsync(uint id);
    Task<List<GenreDto>> GetGenresAsync();
    Task<List<AuthorDto>> GetAuthorsAsync();
}

public class BookService(LibraryContext db) : IBookService
{
    public async Task<List<BookDto>> GetAllAsync(string? search = null)
    {
        var q = db.Books.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            q = q.Where(b => EF.Functions.ILike(b.Title, pattern));
        }
        return await Project(q.OrderBy(b => b.Title)).ToListAsync();
    }

    public async Task<List<BookDto>> GetAvailableAsync() =>
        await Project(db.Books.Where(b => b.Quantity > 0).OrderBy(b => b.Title)).ToListAsync();

    public async Task<BookDto?> GetByIdAsync(uint id) =>
        await Project(db.Books.Where(b => b.Id == id)).FirstOrDefaultAsync();

    public async Task<BookDto> CreateAsync(BookWriteDto dto)
    {
        var book = new Books
        {
            Title = dto.Title,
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

        book.Title = dto.Title;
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
        db.Books.Remove(book);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<GenreDto>> GetGenresAsync() => await db.Genres.AsNoTracking()
                                                              .OrderBy(g => g.Title)
                                                              .Select(g => new GenreDto(g.Id,
                                                                                        g.Title))
                                                              .ToListAsync();

    public async Task<List<AuthorDto>> GetAuthorsAsync() =>
        await db.Authors.AsNoTracking()
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            .Select(a => new AuthorDto(a.Id, a.FirstName, a.LastName))
            .ToListAsync();

    private static IQueryable<BookDto> Project(IQueryable<Books> q) =>
        q.Select(b => new BookDto(b.Id, b.Title, b.Quantity, b.GenreId, b.Genre.Title, b.AuthorId,
                                  b.Author.FirstName + " " + b.Author.LastName));
}

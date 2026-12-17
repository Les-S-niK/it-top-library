
namespace Models;

public class Books : BaseModel
{
    public string Title { get; set; } = null!;
    public uint Quantity { get; set; }

    public uint GenreId { get; set; }
    public Genres Genre { get; set; } = null!;

    public uint AuthorId { get; set; }
    public Authors Author { get; set; } = null!;

    public ICollection<BookRequests> Requests { get; set; } = new List<BookRequests>();
    public ICollection<BookLoans> Loans { get; set; } = new List<BookLoans>();
}

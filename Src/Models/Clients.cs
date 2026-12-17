
namespace Models;

public class Clients : BaseModel
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string HashedPassword { get; set; } = null!;

    public List<BookRequests> Requests { get; set; } = new List<BookRequests>();
    public List<BookLoans> BooksOnHand { get; set; } = new List<BookLoans>();
}

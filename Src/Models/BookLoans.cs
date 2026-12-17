
namespace Models;

public class BookLoans : BaseModel
{
    public uint ClientId { get; set; }
    public Clients Client { get; set; } = null!;

    public uint BookId { get; set; }
    public Books Book { get; set; } = null!;

    public uint EmployeeId { get; set; }
    public Employees Employee { get; set; } = null!;

    public uint Quantity { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReturnedAt { get; set; }
}

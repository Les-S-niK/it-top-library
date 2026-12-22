
namespace Models;

public class BookRequests : BaseModel
{
    public uint ClientId { get; set; }
    public Clients Client { get; set; } = null!;

    public uint BookId { get; set; }
    public Books Book { get; set; } = null!;

    public uint Quantity { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum RequestStatus { Pending, Approved, Rejected, Cancelled, Returned }

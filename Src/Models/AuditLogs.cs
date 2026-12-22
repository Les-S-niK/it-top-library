namespace Models;

public class AuditLogs : BaseModel
{
    public string ActorType { get; set; } = null!;
    public uint ActorId { get; set; }
    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public uint EntityId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

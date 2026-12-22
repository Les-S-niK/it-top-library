using Database;
using Models;

namespace Services;

public interface IAuditService
{
    Task LogAsync(string actorType, uint actorId, string action, string entityType, uint entityId,
                  string details = "");
}

public class AuditService(LibraryContext db) : IAuditService
{
    public async Task LogAsync(string actorType, uint actorId, string action, string entityType,
                               uint entityId, string details = "")
    {
        db.AuditLogs.Add(new AuditLogs
        {
            ActorType = actorType,
            ActorId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
        });
        await db.SaveChangesAsync();
    }
}

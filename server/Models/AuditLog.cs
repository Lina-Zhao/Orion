namespace server.Models;

public class AuditLog
{
    public int Id { get; set; }
    public int ActorUserId { get; set; }
    public required string Action { get; set; } // "Create", "Update", "Delete"
    public required string Entity { get; set; } // "Item", "User"
    public int EntityId { get; set; }
    public string? Payload { get; set; } // JSON string of changes
    public DateTime CreatedAt { get; set; }

    // Navigation
    public AppUser? ActorUser { get; set; }
}

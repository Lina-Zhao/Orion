namespace server.Models;

public class AppUser
{
    public int Id { get; set; }
    public required string Oid { get; set; } // Azure AD Object ID (unique)
    public required string Email { get; set; }
    public required string Name { get; set; }
    public UserRole Role { get; set; } = UserRole.ItemsRead;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}

public enum UserRole
{
    ItemsRead = 0,
    ItemsReadWrite = 1
}

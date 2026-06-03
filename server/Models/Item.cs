namespace server.Models;

public class Item
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? UpdatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ItemStatus Status { get; set; }

    // Navigation
    public AppUser? CreatedByUser { get; set; }
    public AppUser? UpdatedByUser { get; set; }
}

public enum ItemStatus
{
    Active = 0,
    Archived = 1
}

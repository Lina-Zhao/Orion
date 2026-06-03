using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using server.Data;
using server.Models;
using server.Services;
using System.Text.Json;

namespace server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = "Bearer")]
public class ItemsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IUserContextService _userContext;

    public ItemsController(AppDbContext db, IUserContextService userContext)
    {
        _db = db;
        _userContext = userContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetItems()
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        var items = await _db.Items
            .Select(i => new
            {
                i.Id,
                i.Title,
                i.Content,
                CreatedBy = i.CreatedByUser!.Name,
                i.CreatedAt,
                UpdatedAt = i.UpdatedAt,
                i.Status
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetItem(int id)
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        var item = await _db.Items
            .Where(i => i.Id == id)
            .Select(i => new
            {
                i.Id,
                i.Title,
                i.Content,
                CreatedBy = i.CreatedByUser!.Name,
                i.CreatedAt,
                UpdatedAt = i.UpdatedAt,
                i.Status
            })
            .FirstOrDefaultAsync();

        if (item == null)
            return NotFound();

        return Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> CreateItem([FromBody] CreateItemRequest request)
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        if (_userContext.CurrentUser.Role != UserRole.ItemsReadWrite)
            return Forbid("Only users with Items.ReadWrite role can create items");

        var item = new Item
        {
            Title = request.Title,
            Content = request.Content,
            CreatedByUserId = _userContext.CurrentUser.Id,
            CreatedAt = DateTime.UtcNow
        };

        _db.Items.Add(item);
        await _db.SaveChangesAsync();

        // Audit log
        var auditLog = new AuditLog
        {
            ActorUserId = _userContext.CurrentUser.Id,
            Action = "Create",
            Entity = "Item",
            EntityId = item.Id,
            Payload = JsonSerializer.Serialize(new { item.Title, item.Content }),
            CreatedAt = DateTime.UtcNow
        };
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetItem), new { id = item.Id }, new { item.Id, item.Title, item.Content });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateItem(int id, [FromBody] UpdateItemRequest request)
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        if (_userContext.CurrentUser.Role != UserRole.ItemsReadWrite)
            return Forbid("Only users with Items.ReadWrite role can update items");

        var item = await _db.Items.FindAsync(id);
        if (item == null)
            return NotFound();

        var oldPayload = JsonSerializer.Serialize(new { item.Title, item.Content });

        item.Title = request.Title;
        item.Content = request.Content;
        item.UpdatedByUserId = _userContext.CurrentUser.Id;
        item.UpdatedAt = DateTime.UtcNow;

        _db.Items.Update(item);
        await _db.SaveChangesAsync();

        // Audit log
        var auditLog = new AuditLog
        {
            ActorUserId = _userContext.CurrentUser.Id,
            Action = "Update",
            Entity = "Item",
            EntityId = item.Id,
            Payload = JsonSerializer.Serialize(new { old = oldPayload, @new = new { item.Title, item.Content } }),
            CreatedAt = DateTime.UtcNow
        };
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();

        return Ok(new { item.Id, item.Title, item.Content });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteItem(int id)
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        if (_userContext.CurrentUser.Role != UserRole.ItemsReadWrite)
            return Forbid("Only users with Items.ReadWrite role can delete items");

        var item = await _db.Items.FindAsync(id);
        if (item == null)
            return NotFound();

        _db.Items.Remove(item);
        await _db.SaveChangesAsync();

        // Audit log
        var auditLog = new AuditLog
        {
            ActorUserId = _userContext.CurrentUser.Id,
            Action = "Delete",
            Entity = "Item",
            EntityId = id,
            Payload = JsonSerializer.Serialize(new { item.Title, item.Content }),
            CreatedAt = DateTime.UtcNow
        };
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("{id}/archive")]
    public async Task<IActionResult> ArchiveItem(int id)
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        if (_userContext.CurrentUser.Role != UserRole.ItemsReadWrite)
            return Forbid("Only users with Items.ReadWrite role can archive items");

        var item = await _db.Items.FindAsync(id);
        if (item == null)
            return NotFound();

        var oldStatus = item.Status;

        item.Status = ItemStatus.Archived;
        item.UpdatedByUserId = _userContext.CurrentUser.Id;
        item.UpdatedAt = DateTime.UtcNow;

        _db.Items.Update(item);
        await _db.SaveChangesAsync();

        // Audit log
        var auditLog = new AuditLog
        {
            ActorUserId = _userContext.CurrentUser.Id,
            Action = "Archive",
            Entity = "Item",
            EntityId = item.Id,
            Payload = JsonSerializer.Serialize(new { old = oldStatus.ToString(), @new = item.Status.ToString() }),
            CreatedAt = DateTime.UtcNow
        };
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();

        return Ok(new { item.Id, item.Title, item.Content, item.Status });
    }
}

public class CreateItemRequest
{
    public required string Title { get; set; }
    public required string Content { get; set; }
}

public class UpdateItemRequest
{
    public required string Title { get; set; }
    public required string Content { get; set; }
}

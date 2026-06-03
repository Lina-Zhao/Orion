using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using server.Controllers;
using server.Data;
using server.Models;
using server.Services;
using Xunit;

namespace server.Tests;

public class ItemsControllerTests
{
    private static AppDbContext NewInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private sealed class FakeUserContext : IUserContextService
    {
        public AppUser? CurrentUser { get; init; }
        public Task<AppUser> GetOrCreateUserAsync(ClaimsPrincipal user) =>
            Task.FromResult(CurrentUser!);
    }

    [Fact]
    public async Task GetItems_ReturnsSeededItems_ForAuthenticatedUser()
    {
        using var db = NewInMemoryDb();
        var user = new AppUser
        {
            Id = 1,
            Oid = "oid-1",
            Email = "lina@example.com",
            Name = "Lina",
            Role = UserRole.ItemsReadWrite,
        };
        db.Users.Add(user);
        db.Items.Add(new Item
        {
            Id = 1,
            Title = "First",
            Content = "Body",
            CreatedByUserId = 1,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = user });

        var result = await controller.GetItems();

        var ok = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var items = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value);
        Assert.Single(items);
    }

    [Fact]
    public async Task GetItems_ReturnsUnauthorized_WhenNoCurrentUser()
    {
        using var db = NewInMemoryDb();
        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = null });

        var result = await controller.GetItems();

        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(result);
    }

    [Fact]
    public async Task CreateItem_DefaultsToActiveStatus()
    {
        // Note: EF Core InMemory ignores .HasDefaultValue, so this relies on the
        // ItemStatus enum default (Active = 0), not the DB-level default.
        using var db = NewInMemoryDb();
        var user = new AppUser
        {
            Id = 1,
            Oid = "oid-1",
            Email = "lina@example.com",
            Name = "Lina",
            Role = UserRole.ItemsReadWrite,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = user });

        var result = await controller.CreateItem(new CreateItemRequest { Title = "T", Content = "C" });

        Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(result);
        var created = await db.Items.SingleAsync();
        Assert.Equal(ItemStatus.Active, created.Status);
    }

    [Fact]
    public async Task ArchiveItem_SetsArchived_AndWritesAuditLog()
    {
        using var db = NewInMemoryDb();
        var user = new AppUser
        {
            Id = 1,
            Oid = "oid-1",
            Email = "lina@example.com",
            Name = "Lina",
            Role = UserRole.ItemsReadWrite,
        };
        db.Users.Add(user);
        db.Items.Add(new Item
        {
            Id = 1,
            Title = "First",
            Content = "Body",
            CreatedByUserId = 1,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = user });

        var result = await controller.ArchiveItem(1);

        Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var item = await db.Items.SingleAsync();
        Assert.Equal(ItemStatus.Archived, item.Status);
        Assert.Equal(user.Id, item.UpdatedByUserId);

        var audit = await db.AuditLogs.SingleAsync(a => a.Action == "Archive" && a.Entity == "Item" && a.EntityId == 1);
        Assert.NotNull(audit);
    }

    [Fact]
    public async Task ArchiveItem_ReturnsForbid_ForReadOnlyUser()
    {
        using var db = NewInMemoryDb();
        var user = new AppUser
        {
            Id = 1,
            Oid = "oid-1",
            Email = "ro@example.com",
            Name = "ReadOnly",
            Role = UserRole.ItemsRead,
        };
        db.Users.Add(user);
        db.Items.Add(new Item
        {
            Id = 1,
            Title = "First",
            Content = "Body",
            CreatedByUserId = 1,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = user });

        var result = await controller.ArchiveItem(1);

        Assert.IsType<Microsoft.AspNetCore.Mvc.ForbidResult>(result);
        Assert.Empty(db.AuditLogs);
    }

    [Fact]
    public async Task ArchiveItem_ReturnsUnauthorized_WhenNoCurrentUser()
    {
        using var db = NewInMemoryDb();
        var controller = new ItemsController(db, new FakeUserContext { CurrentUser = null });

        var result = await controller.ArchiveItem(1);

        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedResult>(result);
    }
}

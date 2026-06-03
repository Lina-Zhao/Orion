using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using server.Data;
using server.Models;

namespace server.Services;

public interface IUserContextService
{
    Task<AppUser> GetOrCreateUserAsync(ClaimsPrincipal user);
    AppUser? CurrentUser { get; }
}

public class UserContextService : IUserContextService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private AppUser? _currentUser;

    public AppUser? CurrentUser => _currentUser;

    public UserContextService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<AppUser> GetOrCreateUserAsync(ClaimsPrincipal user)
    {
        var oid = user.FindFirst("oid")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = user.FindFirst("preferred_username")?.Value ?? user.FindFirst(ClaimTypes.Email)?.Value ?? "unknown";
        var name = user.FindFirst("name")?.Value ?? user.FindFirst(ClaimTypes.Name)?.Value ?? email.Split("@")[0];

        if (string.IsNullOrEmpty(oid))
        {
            throw new UnauthorizedAccessException("OID claim not found in token.");
        }

        var existingUser = await _db.Users.FirstOrDefaultAsync(u => u.Oid == oid);
        if (existingUser != null)
        {
            _currentUser = existingUser;
            return existingUser;
        }

        // Check if token contains write access role (Items.ReadWrite)
        var writeRole = _config["AuthConfig:WriteRole"] ?? "Items.ReadWrite";
        var tokenRoles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var hasWriteAccess = tokenRoles.Contains(writeRole);

        var newUser = new AppUser
        {
            Oid = oid,
            Email = email,
            Name = name,
            Role = hasWriteAccess ? UserRole.ItemsReadWrite : UserRole.ItemsRead,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Users.Add(newUser);
        await _db.SaveChangesAsync();

        _currentUser = newUser;
        return newUser;
    }
}


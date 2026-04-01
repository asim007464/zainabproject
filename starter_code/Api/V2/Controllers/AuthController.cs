using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using starter_code.Api.V2;
using starter_code.Data;
using starter_code.Models.Entities;

namespace starter_code.Api.V2.Controllers;

[ApiController]
[Route($"{ApiV2Routes.Prefix}/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;

    public AuthController(AppDbContext db)
    {
        _db = db;
    }

    public record RegisterDto(string Fullname);

    /// <summary>Register a new user token (role: User).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Fullname))
            return BadRequest(new { error = "fullname is required" });

        var token = Guid.NewGuid().ToString();
        var entity = new AuthTokenEntity
        {
            FullName = dto.Fullname.Trim(),
            Token = token,
            Role = Roles.User
        };
        _db.AuthTokens.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new
        {
            entity.Id,
            fullname = entity.FullName,
            token = entity.Token,
            role = entity.Role
        });
    }

    /// <summary>Optional: inspect token (requires Bearer).</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var id))
            return Unauthorized();
        var t = await _db.AuthTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();
        return Ok(new { t.Id, fullname = t.FullName, role = t.Role });
    }
}

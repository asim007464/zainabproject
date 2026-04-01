using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using starter_code.Api.V2;
using starter_code.Api.V2.Mapping;
using starter_code.Data;
using starter_code.Models.Entities;

namespace starter_code.Api.V2.Controllers;

[ApiController]
[Route($"{ApiV2Routes.Prefix}/messages")]
public class MessagesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MessagesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Messages.AsNoTracking().OrderByDescending(m => m.CreatedAt).ToListAsync();
        return Ok(list.Select(ApiMapping.ToMessageJson).ToList());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> GetOne(int id)
    {
        var m = await _db.Messages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (m == null) return NotFound(new { error = "Message not found" });
        return Ok(ApiMapping.ToMessageJson(m));
    }

    public record MessageCreateDto(string Fullname, string Email, string? Phone, string Content);

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Create([FromBody] MessageCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Fullname) || string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new { error = "fullname, email, content are required" });
        var m = new Message
        {
            Fullname = dto.Fullname.Trim(),
            Email = dto.Email.Trim(),
            Phone = dto.Phone,
            Content = dto.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Messages.Add(m);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = m.Id }, ApiMapping.ToMessageJson(m));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var m = await _db.Messages.FirstOrDefaultAsync(x => x.Id == id);
        if (m == null) return NotFound(new { error = "Message not found" });
        _db.Messages.Remove(m);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

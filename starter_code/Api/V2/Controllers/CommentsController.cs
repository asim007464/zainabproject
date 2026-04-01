using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using starter_code.Api.V2;
using starter_code.Api.V2.Mapping;
using starter_code.Data;
using starter_code.Extensions;
using starter_code.Models.Entities;

namespace starter_code.Api.V2.Controllers;

[ApiController]
[Route($"{ApiV2Routes.Prefix}/comments")]
public class CommentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CommentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("{eventId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> ListForEvent(int eventId)
    {
        if (!await _db.Events.AnyAsync(e => e.Id == eventId))
            return NotFound(new { error = "Event not found" });
        var list = await _db.Comments.AsNoTracking()
            .Where(c => c.EventId == eventId)
            .OrderBy(c => c.Id)
            .ToListAsync();
        return Ok(list.Select(ApiMapping.ToCommentJson).ToList());
    }

    [HttpGet("{eventId:int}/{commentId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOne(int eventId, int commentId)
    {
        var c = await _db.Comments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == commentId && x.EventId == eventId);
        if (c == null) return NotFound(new { error = "Comment not found" });
        return Ok(ApiMapping.ToCommentJson(c));
    }

    public record CommentWriteDto(string Author, string Content);

    [HttpPost("{eventId:int}")]
    [Authorize(Roles = $"{Roles.User},{Roles.Admin}")]
    public async Task<IActionResult> Create(int eventId, [FromBody] CommentWriteDto dto)
    {
        if (!await _db.Events.AnyAsync(e => e.Id == eventId))
            return NotFound(new { error = "Event not found" });
        if (string.IsNullOrWhiteSpace(dto.Author) || string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new { error = "author and content are required" });

        var tokenId = User.GetAuthTokenId();
        var c = new Comment
        {
            EventId = eventId,
            Author = dto.Author.Trim(),
            Content = dto.Content.Trim(),
            CreatedByAuthTokenId = tokenId
        };
        _db.Comments.Add(c);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { eventId, commentId = c.Id }, ApiMapping.ToCommentJson(c));
    }

    [HttpPut("{eventId:int}/{commentId:int}")]
    [Authorize(Roles = $"{Roles.User},{Roles.Admin}")]
    public async Task<IActionResult> Update(int eventId, int commentId, [FromBody] CommentWriteDto dto)
    {
        var c = await _db.Comments.FirstOrDefaultAsync(x => x.Id == commentId && x.EventId == eventId);
        if (c == null) return NotFound(new { error = "Comment not found" });
        if (string.IsNullOrWhiteSpace(dto.Author) || string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new { error = "author and content are required" });

        if (!User.IsAdmin())
        {
            var tokenId = User.GetAuthTokenId();
            if (c.CreatedByAuthTokenId == null || c.CreatedByAuthTokenId != tokenId)
                return Forbid();
        }

        c.Author = dto.Author.Trim();
        c.Content = dto.Content.Trim();
        await _db.SaveChangesAsync();
        return Ok(ApiMapping.ToCommentJson(c));
    }

    [HttpDelete("{eventId:int}/{commentId:int}")]
    [Authorize(Roles = $"{Roles.User},{Roles.Admin}")]
    public async Task<IActionResult> Delete(int eventId, int commentId)
    {
        var c = await _db.Comments.FirstOrDefaultAsync(x => x.Id == commentId && x.EventId == eventId);
        if (c == null) return NotFound(new { error = "Comment not found" });

        if (User.IsAdmin())
        {
            _db.Comments.Remove(c);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        var tokenId = User.GetAuthTokenId();
        if (c.CreatedByAuthTokenId == null || c.CreatedByAuthTokenId != tokenId)
            return Forbid();

        _db.Comments.Remove(c);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

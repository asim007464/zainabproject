using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using starter_code.Api.V2;
using starter_code.Api.V2.Mapping;
using starter_code.Data;
using starter_code.Models.Entities;

namespace starter_code.Api.V2.Controllers;

[ApiController]
[Route($"{ApiV2Routes.Prefix}/organizers")]
public class OrganizersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrganizersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery] string? withRelated)
    {
        var with = !string.IsNullOrWhiteSpace(withRelated);
        if (with)
        {
            var list = await _db.Organizers.AsNoTracking()
                .Include(o => o.Events)
                .ThenInclude(e => e.Comments)
                .Include(o => o.Events)
                .ThenInclude(e => e.Organizer)
                .OrderBy(o => o.Fullname)
                .ToListAsync();
            return Ok(list.Select(o => ApiMapping.ToOrganizerJson(o, true)).ToList());
        }

        var simple = await _db.Organizers.AsNoTracking().OrderBy(o => o.Fullname).ToListAsync();
        return Ok(simple.Select(o => ApiMapping.ToOrganizerJson(o, false)).ToList());
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOne(int id, [FromQuery] string? withRelated)
    {
        var with = !string.IsNullOrWhiteSpace(withRelated);
        Organizer? o;
        if (with)
        {
            o = await _db.Organizers.AsNoTracking()
                .Include(x => x.Events)
                .ThenInclude(e => e.Comments)
                .Include(x => x.Events)
                .ThenInclude(e => e.Organizer)
                .FirstOrDefaultAsync(x => x.Id == id);
        }
        else
        {
            o = await _db.Organizers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        }

        if (o == null) return NotFound(new { error = "Organizer not found" });
        return Ok(ApiMapping.ToOrganizerJson(o, with));
    }

    public record OrganizerDto(string Fullname, string Email, string? ImageUrl);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create([FromBody] OrganizerDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Fullname) || string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { error = "fullname and email are required" });
        var o = new Organizer
        {
            Fullname = dto.Fullname.Trim(),
            Email = dto.Email.Trim(),
            ImageUrl = dto.ImageUrl
        };
        _db.Organizers.Add(o);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetOne), new { id = o.Id }, ApiMapping.ToOrganizerJson(o, false));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] OrganizerDto dto)
    {
        var o = await _db.Organizers.FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return NotFound(new { error = "Organizer not found" });
        if (string.IsNullOrWhiteSpace(dto.Fullname) || string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { error = "fullname and email are required" });
        o.Fullname = dto.Fullname.Trim();
        o.Email = dto.Email.Trim();
        o.ImageUrl = dto.ImageUrl;
        await _db.SaveChangesAsync();
        return Ok(ApiMapping.ToOrganizerJson(o, false));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var o = await _db.Organizers.FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return NotFound(new { error = "Organizer not found" });
        var hasEvents = await _db.Events.AnyAsync(e => e.OrganizerId == id);
        if (hasEvents)
            return BadRequest(new { error = "Cannot delete organizer that still has events" });
        _db.Organizers.Remove(o);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using starter_code.Api.V2.Mapping;
using starter_code.Api.V2;
using starter_code.Data;
using starter_code.Extensions;
using starter_code.Models.Entities;

namespace starter_code.Api.V2.Controllers;

[ApiController]
[Route($"{ApiV2Routes.Prefix}/events")]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _db;

    public EventsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? search,
        [FromQuery] string? title,
        [FromQuery] string? description,
        [FromQuery] string? location)
    {
        var q = _db.Events.AsNoTracking().AsQueryable();
        q = ApplyFilters(q, category, search, title, description, location);
        var list = await q
            .Include(e => e.Organizer)
            .Include(e => e.Comments)
            .OrderBy(e => e.EventDate)
            .ToListAsync();
        return Ok(list.Select(ApiMapping.ToEventJson).ToList());
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOne(int id)
    {
        var e = await _db.Events.AsNoTracking()
            .Include(x => x.Organizer)
            .Include(x => x.Comments)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return NotFound(new { error = "Event not found" });
        return Ok(ApiMapping.ToEventJson(e));
    }

    public record EventCreateDto(
        string Category, string Title, string Description, string Location,
        DateTime? EventDate, int? OrganizerId, string? ImageUrls);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create([FromBody] EventCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Category) || string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) || string.IsNullOrWhiteSpace(dto.Location))
            return BadRequest(new { error = "category, title, description, location are required" });

        var ev = new Event
        {
            Category = dto.Category.Trim(),
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Location = dto.Location.Trim(),
            EventDate = dto.EventDate,
            OrganizerId = dto.OrganizerId,
            ImageUrls = dto.ImageUrls
        };
        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        var created = await _db.Events.AsNoTracking()
            .Include(x => x.Organizer)
            .Include(x => x.Comments)
            .FirstAsync(x => x.Id == ev.Id);
        return CreatedAtAction(nameof(GetOne), new { id = ev.Id }, ApiMapping.ToEventJson(created));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] EventCreateDto dto)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound(new { error = "Event not found" });
        if (string.IsNullOrWhiteSpace(dto.Category) || string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) || string.IsNullOrWhiteSpace(dto.Location))
            return BadRequest(new { error = "category, title, description, location are required" });

        ev.Category = dto.Category.Trim();
        ev.Title = dto.Title.Trim();
        ev.Description = dto.Description.Trim();
        ev.Location = dto.Location.Trim();
        ev.EventDate = dto.EventDate;
        ev.OrganizerId = dto.OrganizerId;
        ev.ImageUrls = dto.ImageUrls;
        await _db.SaveChangesAsync();

        var updated = await _db.Events.AsNoTracking()
            .Include(x => x.Organizer)
            .Include(x => x.Comments)
            .FirstAsync(x => x.Id == id);
        return Ok(ApiMapping.ToEventJson(updated));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound(new { error = "Event not found" });
        _db.Events.Remove(ev);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static IQueryable<Event> ApplyFilters(
        IQueryable<Event> q,
        string? category,
        string? search,
        string? title,
        string? description,
        string? location)
    {
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(e => e.Category.ToLower() == category.Trim().ToLower());
        if (!string.IsNullOrWhiteSpace(title))
        {
            var t = title.Trim().ToLower();
            q = q.Where(e => e.Title.ToLower().Contains(t));
        }

        if (!string.IsNullOrWhiteSpace(description))
        {
            var d = description.Trim().ToLower();
            q = q.Where(e => e.Description.ToLower().Contains(d));
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var l = location.Trim().ToLower();
            q = q.Where(e => e.Location.ToLower().Contains(l));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(e =>
                e.Title.ToLower().Contains(s) ||
                e.Description.ToLower().Contains(s) ||
                e.Location.ToLower().Contains(s));
        }

        return q;
    }
}

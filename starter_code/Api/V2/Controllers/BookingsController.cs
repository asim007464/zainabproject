using System.Security.Cryptography;
using System.Text;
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
[Route($"{ApiV2Routes.Prefix}/bookings")]
[Authorize(Roles = $"{Roles.User},{Roles.Admin}")]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookingsController(AppDbContext db)
    {
        _db = db;
    }

    public record BookingRequestDto(int EventId);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BookingRequestDto dto)
    {
        if (!await _db.Events.AnyAsync(e => e.Id == dto.EventId))
            return NotFound(new { error = "Event not found" });

        var tokenId = User.GetAuthTokenId();
        var duplicate = await _db.Bookings.AnyAsync(b =>
            b.EventId == dto.EventId && b.AuthTokenId == tokenId && !b.Cancelled);
        if (duplicate)
            return Conflict(new { error = "You already have an active booking for this event" });

        var ticket = GenerateTicketCode();
        var b = new Booking
        {
            EventId = dto.EventId,
            AuthTokenId = tokenId,
            TicketCode = ticket,
            CreatedAt = DateTime.UtcNow,
            Cancelled = false
        };
        _db.Bookings.Add(b);
        await _db.SaveChangesAsync();

        var full = await _db.Bookings.AsNoTracking()
            .Include(x => x.Event)
            .Include(x => x.AuthToken)
            .FirstAsync(x => x.Id == b.Id);

        return CreatedAtAction(nameof(GetOne), new { id = b.Id }, ApiMapping.ToBookingJson(full));
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        if (User.IsAdmin())
        {
            var all = await _db.Bookings.AsNoTracking()
                .Include(b => b.Event)
                .Include(b => b.AuthToken)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
            return Ok(all.Select(ApiMapping.ToBookingJson).ToList());
        }

        var tokenId = User.GetAuthTokenId();
        var mine = await _db.Bookings.AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.AuthToken)
            .Where(b => b.AuthTokenId == tokenId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
        return Ok(mine.Select(ApiMapping.ToBookingJson).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var b = await _db.Bookings.AsNoTracking()
            .Include(x => x.Event)
            .Include(x => x.AuthToken)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (b == null) return NotFound(new { error = "Booking not found" });

        if (!User.IsAdmin() && b.AuthTokenId != User.GetAuthTokenId())
            return Forbid();

        return Ok(ApiMapping.ToBookingJson(b));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var b = await _db.Bookings.FirstOrDefaultAsync(x => x.Id == id);
        if (b == null) return NotFound(new { error = "Booking not found" });

        if (User.IsAdmin())
        {
            b.Cancelled = true;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        if (b.AuthTokenId != User.GetAuthTokenId())
            return Forbid();

        b.Cancelled = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static string GenerateTicketCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(9);
        var sb = new StringBuilder(12);
        foreach (var t in bytes)
            sb.Append((char)('A' + (t % 26)));
        sb.Append(RandomNumberGenerator.GetInt32(1000, 9999));
        return sb.ToString();
    }
}

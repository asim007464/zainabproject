using starter_code.Models.Entities;

namespace starter_code.Api.V2.Mapping;

/// <summary>JSON projections for API responses (camelCase via global JSON options).</summary>
public static class ApiMapping
{
    public static object ToEventJson(Event e)
    {
        var images = string.IsNullOrWhiteSpace(e.ImageUrls)
            ? Array.Empty<string>()
            : e.ImageUrls.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new
        {
            e.Id,
            e.Category,
            e.Title,
            e.Description,
            e.Location,
            eventDate = e.EventDate,
            e.OrganizerId,
            imageUrls = e.ImageUrls,
            organizer = e.Organizer == null ? null : ToOrganizerJson(e.Organizer, false),
            comments = e.Comments.Select(ToCommentJson).ToList(),
            images
        };
    }

    public static object ToOrganizerJson(Organizer o, bool withEvents)
    {
        if (!withEvents)
        {
            return new
            {
                o.Id,
                fullname = o.Fullname,
                o.Email,
                imageUrl = o.ImageUrl,
                events = (object?)null
            };
        }

        return new
        {
            o.Id,
            fullname = o.Fullname,
            o.Email,
            imageUrl = o.ImageUrl,
            events = o.Events.Select(ToEventJson).ToList()
        };
    }

    public static object ToCommentJson(Comment c) =>
        new
        {
            c.Id,
            c.EventId,
            c.Author,
            c.Content,
            createdByAuthTokenId = c.CreatedByAuthTokenId
        };

    public static object ToMessageJson(Message m) =>
        new { m.Id, m.Fullname, m.Email, m.Phone, m.Content, createdAt = m.CreatedAt };

    public static object ToBookingJson(Booking b) =>
        new
        {
            b.Id,
            b.EventId,
            eventTitle = b.Event.Title,
            b.AuthTokenId,
            attendeeName = b.AuthToken.FullName,
            b.TicketCode,
            createdAt = b.CreatedAt,
            b.Cancelled
        };
}

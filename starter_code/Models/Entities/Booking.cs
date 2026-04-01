namespace starter_code.Models.Entities;

public class Booking
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public int AuthTokenId { get; set; }
    public AuthTokenEntity AuthToken { get; set; } = null!;
    public string TicketCode { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Cancelled { get; set; }
}

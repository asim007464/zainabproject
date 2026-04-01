namespace starter_code.Models.Entities;

public class Event
{
    public int Id { get; set; }
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime? EventDate { get; set; }
    public int? OrganizerId { get; set; }
    public Organizer? Organizer { get; set; }
    public string? ImageUrls { get; set; }
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

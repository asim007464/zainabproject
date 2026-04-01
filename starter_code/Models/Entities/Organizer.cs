namespace starter_code.Models.Entities;

public class Organizer
{
    public int Id { get; set; }
    public string Fullname { get; set; } = "";
    public string Email { get; set; } = "";
    public string? ImageUrl { get; set; }
    public ICollection<Event> Events { get; set; } = new List<Event>();
}

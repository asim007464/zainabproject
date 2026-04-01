namespace starter_code.Models.Entities;

public class Message
{
    public int Id { get; set; }
    public string Fullname { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

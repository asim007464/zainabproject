namespace starter_code.Models.Entities;

public class Comment
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string Author { get; set; } = "";
    public string Content { get; set; } = "";
    public int? CreatedByAuthTokenId { get; set; }
    public AuthTokenEntity? CreatedBy { get; set; }
}

namespace starter_code.Models.Entities;

public class AuthTokenEntity
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Token { get; set; } = "";
    public string Role { get; set; } = Roles.User;
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

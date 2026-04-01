using Microsoft.EntityFrameworkCore;
using starter_code.Models.Entities;

namespace starter_code.Data;

public static class DbInitializer
{
    public static void Seed(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        var adminToken = config["SeedTokens:Admin"] ?? "a1111111-1111-1111-1111-111111111111";
        var userToken = config["SeedTokens:User"] ?? "b2222222-2222-2222-2222-222222222222";

        if (!db.AuthTokens.Any(t => t.Token == adminToken))
        {
            db.AuthTokens.Add(new AuthTokenEntity
            {
                FullName = "Demo Admin",
                Token = adminToken,
                Role = Roles.Admin
            });
        }

        if (!db.AuthTokens.Any(t => t.Token == userToken))
        {
            db.AuthTokens.Add(new AuthTokenEntity
            {
                FullName = "Demo User",
                Token = userToken,
                Role = Roles.User
            });
        }

        if (!db.Organizers.Any())
        {
            var org = new Organizer
            {
                Fullname = "Alex Organizer",
                Email = "alex@example.com",
                ImageUrl = "https://picsum.photos/seed/org1/200/200"
            };
            db.Organizers.Add(org);
            db.SaveChanges();

            db.Events.Add(new Event
            {
                Category = "Tech",
                Title = "Intro to ASP.NET Core",
                Description = "Hands-on workshop covering Web API and EF Core.",
                Location = "London",
                EventDate = DateTime.UtcNow.AddDays(14),
                OrganizerId = org.Id,
                ImageUrls = "https://picsum.photos/seed/e1/800/400"
            });
            db.Events.Add(new Event
            {
                Category = "Music",
                Title = "Summer Jazz Night",
                Description = "Live jazz in the park.",
                Location = "Manchester",
                EventDate = DateTime.UtcNow.AddDays(30),
                OrganizerId = org.Id,
                ImageUrls = "https://picsum.photos/seed/e2/800/400"
            });
            db.SaveChanges();

            var ev1 = db.Events.OrderBy(e => e.Id).First();
            db.Comments.Add(new Comment
            {
                EventId = ev1.Id,
                Author = "Guest Reader",
                Content = "Looking forward to this!",
                CreatedByAuthTokenId = null
            });
        }

        db.SaveChanges();
    }
}

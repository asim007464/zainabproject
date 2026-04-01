using Microsoft.EntityFrameworkCore;
using starter_code.Models.Entities;

namespace starter_code.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<AuthTokenEntity> AuthTokens => Set<AuthTokenEntity>();
    public DbSet<Organizer> Organizers => Set<Organizer>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuthTokenEntity>(e =>
        {
            e.HasIndex(x => x.Token).IsUnique();
            e.Property(x => x.FullName).IsRequired();
            e.Property(x => x.Token).IsRequired();
            e.Property(x => x.Role).IsRequired().HasMaxLength(32);
        });

        modelBuilder.Entity<Organizer>(e =>
        {
            e.Property(x => x.Fullname).IsRequired();
            e.Property(x => x.Email).IsRequired();
        });

        modelBuilder.Entity<Event>(e =>
        {
            e.HasOne(x => x.Organizer)
                .WithMany(o => o.Events)
                .HasForeignKey(x => x.OrganizerId)
                .OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Category).IsRequired();
            e.Property(x => x.Title).IsRequired();
            e.Property(x => x.Description).IsRequired();
            e.Property(x => x.Location).IsRequired();
        });

        modelBuilder.Entity<Comment>(e =>
        {
            e.HasOne(x => x.Event)
                .WithMany(ev => ev.Comments)
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.CreatedBy)
                .WithMany(t => t.Comments)
                .HasForeignKey(x => x.CreatedByAuthTokenId)
                .OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Author).IsRequired();
            e.Property(x => x.Content).IsRequired();
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.Property(x => x.Fullname).IsRequired();
            e.Property(x => x.Email).IsRequired();
            e.Property(x => x.Content).IsRequired();
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasOne(x => x.Event)
                .WithMany(ev => ev.Bookings)
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.AuthToken)
                .WithMany(t => t.Bookings)
                .HasForeignKey(x => x.AuthTokenId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.TicketCode).IsRequired();
            e.HasIndex(x => new { x.EventId, x.AuthTokenId, x.Cancelled });
        });
    }
}

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace TickVibe.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model){
        base.OnModelCreating(model);
        model.Entity<TicketPlan>(); model.Entity<Document>(); model.Entity<ReadMarker>();
        model.Entity<DirectoryEntry>(); model.Entity<Topic>();
    }
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
}
public enum Stage { Open, Assigned, InProgress, Resolved, Closed, OnHold, Rejected, Escalated }
public enum Priority { Low, Normal, High, Urgent }
public class Ticket
{
    public int Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Subject { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public Priority Priority { get; set; }
    public Stage Stage { get; set; }
    public string? AgentId { get; set; }
    public int? Rating { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<Note> History { get; set; } = [];
}
public class Note
{
    public int Id { get; set; }
    public required string Author { get; set; }
    public required string Body { get; set; }
    public DateTime Sent { get; set; } = DateTime.UtcNow;
}


public class Article
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
}

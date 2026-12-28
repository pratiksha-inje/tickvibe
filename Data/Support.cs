using Microsoft.EntityFrameworkCore;
namespace TickVibe.Data;

public class TicketPlan
{
    public int Id { get; set; }
    public DateTime Due { get; set; }
    public string Kind { get; set; } = "General";
}
public class Topic
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Kind { get; set; }
    public int Hours { get; set; }
}
public class Document
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public required string Name { get; set; }
    public required byte[] Bytes { get; set; }
}
public class ReadMarker
{
    public required string Id { get; set; }
    public Guid Version { get; set; }
}
public class DirectoryEntry
{
    public required string Id { get; set; }
    public required string FullName { get; set; }
    public required string Location { get; set; }
    public required string Department { get; set; }
}

public static class Support
{
    public static async Task InstallAsync(ApplicationDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS TicketPlan (Id INTEGER PRIMARY KEY, Due TEXT NOT NULL, Kind TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Topic (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL, Kind TEXT NOT NULL, Hours INTEGER NOT NULL, UNIQUE(Name,Kind));
            CREATE TABLE IF NOT EXISTS Document (Id INTEGER PRIMARY KEY, TicketId INTEGER NOT NULL, Name TEXT NOT NULL, Bytes BLOB NOT NULL);
            CREATE INDEX IF NOT EXISTS IX_Document_TicketId ON Document(TicketId);
            CREATE TABLE IF NOT EXISTS ReadMarker (Id TEXT PRIMARY KEY, Version TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS DirectoryEntry (Id TEXT PRIMARY KEY, FullName TEXT NOT NULL, Location TEXT NOT NULL, Department TEXT NOT NULL);
            INSERT OR IGNORE INTO TicketPlan SELECT Id,datetime(Created,'+24 hours'),'General' FROM Tickets;
            """);
    }
}


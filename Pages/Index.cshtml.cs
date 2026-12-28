using TickVibe.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace TickVibe.Pages;

[Authorize]
public class IndexModel(ApplicationDbContext db) : PageModel
{
    public string Account => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public bool Agent => User.IsInRole("Agent");
    public List<Ticket> Items { get; private set; } = [];
    public Ticket? Selected { get; private set; }
    public List<Topic> Topics {get;private set;}=[];
    public string Search { get; private set; } = "";
    private IQueryable<Ticket> Visible => db.Tickets.Where(t => Agent || t.OwnerId == Account);

    public async Task<IActionResult> OnGetVersionAsync(int id)
    {
        var ticket = await Visible.AsNoTracking().Where(t => t.Id == id)
            .Select(t => new { t.Version }).SingleOrDefaultAsync();
        return ticket == null ? NotFound() : new JsonResult(ticket);
    }

    public async Task<IActionResult> OnGetAsync(int? id, string? search)
    {
        Topics=await db.Set<Topic>().AsNoTracking().ToListAsync();
        Search = search?.Trim() ?? "";
        if (Search.Length > 100) return BadRequest();
        Items = await Visible.AsNoTracking().Where(t => t.Subject.Contains(Search))
            .OrderByDescending(t => t.Id).Take(100).ToListAsync();
        if (id != null)
        {
            Selected = await Visible.AsNoTracking().Include(t => t.History).SingleOrDefaultAsync(t => t.Id == id);
            if (Selected == null) return NotFound();
            var key=Account+":"+Selected.Id;
            var stamp=Selected.Version;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT OR REPLACE INTO ReadMarker (Id,Version) VALUES ({key},{stamp})");
        }
        return Page();
    }
    public async Task<IActionResult> OnPostCreateAsync(string subject, string description, string? category, Priority priority, int? topicId)
    {
        var topic=topicId.HasValue?await db.Set<Topic>().FindAsync(topicId.Value):null;
        if(topic!=null)category=topic.Name;
        if (!ModelState.IsValid || !Enum.IsDefined(priority) || string.IsNullOrWhiteSpace(subject)
            || subject.Length > 250 || string.IsNullOrWhiteSpace(description) || description.Length > 4000
            || string.IsNullOrWhiteSpace(category) || category.Length > 60) return BadRequest();
        var ticket = new Ticket { OwnerId=Account, Subject=subject.Trim(), Description=description.Trim(),
            Category=category.Trim(), Priority=priority };
        await using var tx=await db.Database.BeginTransactionAsync();
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        db.Add(new TicketPlan{Id=ticket.Id,Due=ticket.Created.AddHours(topic?.Hours??24),Kind=topic?.Kind??"General"});
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToPage(new { id=ticket.Id });
    }
    public async Task<IActionResult> OnPostUpdateAsync(int id, Guid version, string command, string? message, int? rating, int? staffRating, int? satisfaction)
    {
        var t = await Visible.SingleOrDefaultAsync(t => t.Id == id);
        if (t == null) return NotFound();
        if (t.Version != version) return StatusCode(409);
        var assigned = Agent && t.AgentId == Account;
        switch (command)
        {
            case "Claim" when Agent && t.Stage == Stage.Open:
                t.AgentId = Account; t.Stage = Stage.Assigned; break;
            case "Start" when assigned && t.Stage == Stage.Assigned:
                t.Stage = Stage.InProgress; break;
            case "Resolve" when assigned && t.Stage == Stage.InProgress:
                t.Stage = Stage.Resolved; break;
            case "Reopen" when t.OwnerId == Account && t.Stage is Stage.Resolved or Stage.Rejected:
                t.Stage = Stage.Open; t.AgentId = null; break;
            case "Close" when t.OwnerId == Account && t.Stage == Stage.Resolved && rating is >= 1 and <= 5:
                if (staffRating is not (>=1 and <=5) || satisfaction is not (>=1 and <=5) || message?.Length>2000) return BadRequest();
                t.History.Add(new Note { Author="Customer", Body=$"Staff {staffRating}/5 · Satisfaction {satisfaction}/5 · {message?.Trim()}" });
                t.Stage = Stage.Closed; t.Rating = rating; break;
            case "Reply" when !string.IsNullOrWhiteSpace(message) && message.Length <= 2000 && t.Stage != Stage.Closed:
                break;
            default: return BadRequest();
        }
        t.Version = Guid.NewGuid();
        t.History.Add(new Note { Author=Agent ? "Agent" : "Customer",
            Body=command=="Reply" ? message!.Trim() : $"Status → {t.Stage}" });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return StatusCode(409); }
        return RedirectToPage(new { id });
    }
}

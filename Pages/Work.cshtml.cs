using TickVibe.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text;

namespace TickVibe.Pages;

[Authorize, RequestSizeLimit(2400000)]
public class WorkModel(ApplicationDbContext db,UserManager<IdentityUser> users) : PageModel
{
    public bool Lead => User.IsInRole("Leader")||User.IsInRole("Administrator");
    public string Account => users.GetUserId(User)!;
    private IQueryable<Ticket> Visible => db.Tickets.Where(x=>User.IsInRole("Agent")||x.OwnerId==Account);
    public Ticket Item {get;private set;}=null!;
    public TicketPlan Plan {get;private set;}=null!;
    public IList<IdentityUser> Agents {get;private set;}=[];
    public Dictionary<int,string> Files {get;private set;}=[];
    public async Task<IActionResult> OnGetAsync(int id)
    {
        var t=await Visible.SingleOrDefaultAsync(x=>x.Id==id);
        if(t==null)return NotFound();
        Item=t;
        Plan=await db.Set<TicketPlan>().SingleAsync(x=>x.Id==id);
        Files=await db.Set<Document>().Where(x=>x.TicketId==id).Select(x=>new{x.Id,x.Name}).ToDictionaryAsync(x=>x.Id,x=>x.Name);
        if(Lead) Agents=await users.GetUsersInRoleAsync("Agent");
        return Page();
    }
    public async Task<IActionResult> OnGetDownloadAsync(int id)
    {
        var file=await db.Set<Document>().Where(d=>d.Id==id && Visible.Any(t=>t.Id==d.TicketId)).SingleOrDefaultAsync();
        if(file==null)return NotFound();
        return File(file.Bytes,"application/octet-stream",file.Name);
    }

    public async Task<IActionResult> OnPostAsync(int id,Guid version,string command,string? agent,string? reason,string? subject,string? description,Priority priority,int hours,IFormFile? upload)
    {
        var t=await Visible.Include(x=>x.History).SingleOrDefaultAsync(x=>x.Id==id);
        if(t==null)return NotFound();
        if(version!=t.Version)return StatusCode(409);
        if(t.Stage==Stage.Closed||reason?.Length>500)return BadRequest();
        var plan=await db.Set<TicketPlan>().SingleAsync(x=>x.Id==id);
        bool staff=Lead||User.IsInRole("Agent")&&t.AgentId==Account;
        string text;
        switch(command)
        {
            case "Assign" when Lead && agent!=null:
                var target=await users.FindByIdAsync(agent);
                if(target==null||!await users.IsInRoleAsync(target,"Agent"))return BadRequest();
                t.AgentId=agent;t.Stage=Stage.Assigned;text="Assigned to support staff";break;
            case "Escalate" when staff && !string.IsNullOrWhiteSpace(reason):
                t.AgentId=null;t.Stage=Stage.Escalated;text="Transferred to team lead: "+reason;break;
            case "Hold" when staff && !string.IsNullOrWhiteSpace(reason):
                t.Stage=Stage.OnHold;text="On hold: "+reason;break;
            case "Resume" when staff && t.Stage==Stage.OnHold && t.AgentId!=null:
                t.Stage=Stage.InProgress;text="Work resumed";break;
            case "Reject" when Lead && !string.IsNullOrWhiteSpace(reason):
                t.Stage=Stage.Rejected;text="Rejected: "+reason;break;
            case "Close" when Lead && !string.IsNullOrWhiteSpace(reason):
                t.Stage=Stage.Closed;text="Closed by lead: "+reason;break;
            case "Extend" when Lead && hours is >=1 and <=8760 && !string.IsNullOrWhiteSpace(reason):
                plan.Due=plan.Due.AddHours(hours);text=$"Deadline extended by {hours}h: {reason}";break;
            case "Edit" when staff || t.OwnerId==Account && t.Stage==Stage.Open:
                if(string.IsNullOrWhiteSpace(subject)||subject.Length>250||string.IsNullOrWhiteSpace(description)||description.Length>4000||!Enum.IsDefined(priority))return BadRequest();
                t.Subject=subject.Trim();t.Description=description.Trim();t.Priority=priority;text="Ticket details updated";break;
            case "Attach" when upload!=null && upload.Length is >0 and <=2097152:
                var name=Path.GetFileName(upload.FileName);
                if(name.Length>120||await db.Set<Document>().CountAsync(d=>d.TicketId==id)>=10)return BadRequest();
                using(var stream=new MemoryStream()){
                    await upload.CopyToAsync(stream);
                    var bytes=stream.ToArray();
                    bool valid=Path.GetExtension(name).ToLowerInvariant() switch {
                        ".png"=>bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10}),
                        ".jpg" or ".jpeg"=>bytes.AsSpan().StartsWith(new byte[]{255,216,255}),
                        ".pdf"=>bytes.AsSpan().StartsWith("%PDF-"u8),
                        _=>false};
                    if(!valid)return BadRequest("Select a PDF, PNG or JPEG.");
                    db.Add(new Document{TicketId=id,Name=name,Bytes=bytes});
                }
                text="Attached "+name;break;
            default:return BadRequest("Review permissions, reason and attachment size.");
        }
        t.Version=Guid.NewGuid();
        t.History.Add(new Note{Author=Lead?"Team lead":staff?"Agent":"Customer",Body=text});
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return StatusCode(409);}
        return RedirectToPage("/Index",new{id});
    }
}

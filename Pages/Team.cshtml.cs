using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TickVibe.Data;

namespace TickVibe.Pages;

[Authorize(Roles="Leader,Administrator")]
public class TeamModel(ApplicationDbContext db, UserManager<IdentityUser> users) : PageModel
{
    public List<IdentityUser> Accounts { get; private set; } = [];
    public Dictionary<string,DirectoryEntry> Details { get; private set; } = [];
    public Dictionary<string,string> Roles { get; private set; } = [];
    public List<Topic> Topics {get;private set;} = [];
    public async Task OnGetAsync()
    {
        Accounts = await users.Users.OrderBy(x=>x.Email).ToListAsync();
        foreach(var u in Accounts) Roles[u.Id] = string.Join(", ", await users.GetRolesAsync(u));
        Details = await db.Set<DirectoryEntry>().ToDictionaryAsync(x=>x.Id);
        Topics = await db.Set<Topic>().ToListAsync();
    }
    public async Task<IActionResult> OnPostTopicAsync(int id,string name,string kind,int hours)
    {
        if (!User.IsInRole("Administrator")) return Forbid();
        if (!ModelState.IsValid || name.Length>60 || kind.Length>60 || hours is <1 or >8760) return BadRequest();
        var topic = id==0 ? new Topic{Name=name,Kind=kind} : await db.Set<Topic>().FindAsync(id);
        if(topic==null)return NotFound();
        topic.Name=name.Trim();topic.Kind=kind.Trim();topic.Hours=hours;
        if(id==0)db.Add(topic);
        try {await db.SaveChangesAsync();}catch(DbUpdateException){return BadRequest("Check for a duplicate category and type.");}
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostPersonAsync(string id,string fullName,string? department,string? location,string role)
    {
        if(!User.IsInRole("Administrator"))return Forbid();
        var u=await users.FindByIdAsync(id);
        if(u==null||!ModelState.IsValid||fullName.Length>120||department?.Length>80||location?.Length>160)return BadRequest();
        if(role is not ("Customer" or "Agent" or "Leader")) return BadRequest();
        if(await users.IsInRoleAsync(u,"Administrator"))return Forbid();
        if(role=="Customer" && await db.Tickets.AnyAsync(t=>t.AgentId==id && t.Stage!=Stage.Closed))
            return BadRequest("Reassign active tickets first.");
        await using var tx=await db.Database.BeginTransactionAsync();
        var roles=await users.GetRolesAsync(u);
        if(roles.Count>0 && !(await users.RemoveFromRolesAsync(u,roles)).Succeeded)return BadRequest();
        if(role!="Customer" && !(await users.AddToRoleAsync(u,"Agent")).Succeeded)return BadRequest();
        if(role=="Leader" && !(await users.AddToRoleAsync(u,"Leader")).Succeeded)return BadRequest();
        var detail=await db.Set<DirectoryEntry>().FindAsync(id);
        if(detail==null){detail=new DirectoryEntry{Id=id,FullName=fullName,Department="",Location=""};db.Add(detail);}
        detail.FullName=fullName.Trim();detail.Location=location??"";detail.Department=department??"";
        if(!(await users.UpdateSecurityStampAsync(u)).Succeeded)return BadRequest();
        await db.SaveChangesAsync();await tx.CommitAsync();
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostCreateAsync(string email,string password)
    {
        if(!User.IsInRole("Administrator"))return Forbid();
        if(!ModelState.IsValid||password.Length>128)return BadRequest();
        var r=await users.CreateAsync(new IdentityUser{Email=email,UserName=email},password);
        if(!r.Succeeded)return BadRequest(string.Join(" ",r.Errors.Select(x=>x.Description)));
        return RedirectToPage();
    }
}

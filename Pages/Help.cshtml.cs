using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TickVibe.Data;

namespace TickVibe.Pages;

[Authorize]
public class HelpModel(ApplicationDbContext db) : PageModel
{
    public List<Article> Articles { get; private set; } = [];
    public async Task OnGetAsync(string? query)
    {
        var list = db.Articles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
            list = list.Where(a => a.Title.Contains(query) || a.Body.Contains(query));
        Articles = await list.OrderByDescending(a => a.Id).Take(50).ToListAsync();
    }
    public async Task<IActionResult> OnPostAsync(string title, string body, int id = 0)
    {
        if (!User.IsInRole("Agent")) return Forbid();
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body)
            || title.Length > 150 || body.Length > 5000) return BadRequest();
        var article=id==0 ? new Article{Title=title,Body=body} : await db.Articles.FindAsync(id);
        if(article==null)return NotFound();
        article.Title=title.Trim();article.Body=body.Trim();
        if(id==0)db.Articles.Add(article);
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}

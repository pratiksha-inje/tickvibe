using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TickVibe.Data;
using System.Text;
namespace TickVibe.Pages;
[Authorize(Roles="Agent")]
public class ExportModel(ApplicationDbContext db):PageModel
{
    public async Task<IActionResult> OnGetAsync()
    {
        var csv=new StringBuilder("ID,CreatedUTC,Category,Priority,Stage,Rating,Subject\r\n");
        foreach(var t in await db.Tickets.AsNoTracking().OrderBy(t=>t.Id).ToListAsync())
            csv.AppendLine($"{t.Id},{t.Created:O},{Safe(t.Category)},{t.Priority},{t.Stage},{t.Rating},{Safe(t.Subject)}");
        return File(Encoding.UTF8.GetBytes(csv.ToString()),"text/csv","tickets.csv");
    }
    private static string Safe(string value) => "\"'"+value.Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ")+"\"";
}

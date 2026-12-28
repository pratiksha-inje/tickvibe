using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TickVibe.Data;

var builder = WebApplication.CreateBuilder(args);
var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TickVibe");
Directory.CreateDirectory(folder);
var path = builder.Configuration["TicketDatabase"] ?? Path.Combine(folder, "tickets-v1.db");
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString()));
builder.Services.AddDefaultIdentity<IdentityUser>(o => {
    o.Password.RequiredLength = 12;
    o.User.RequireUniqueEmail = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(o => {
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(2);
});
builder.Services.Configure<SecurityStampValidatorOptions>(o=>o.ValidationInterval=TimeSpan.Zero);
builder.Services.AddTransient<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, SupportMail>();
builder.Services.AddRazorPages();
builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = 429;
    options.AddPolicy("reset", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        "local-reset", _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions {
            Window = TimeSpan.FromMinutes(5), PermitLimit = 6
        }));
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    await Support.InstallAsync(db);
    if (args.Length == 2 && args[0] is "--agent" or "--admin" or "--leader")
    {
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var account = await users.FindByIdAsync(args[1]) ?? throw new Exception("Check user ID");
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach(var name in new[]{"Agent","Leader","Administrator"})
            if(!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new IdentityRole(name));
        if (!await roles.RoleExistsAsync("Agent")) await roles.CreateAsync(new IdentityRole("Agent"));
        if (!await users.IsInRoleAsync(account,"Agent") && !(await users.AddToRoleAsync(account,"Agent")).Succeeded) throw new Exception("Could not grant role");
        var extra=args[0]=="--admin"?"Administrator":args[0]=="--leader"?"Leader":"Agent";
        if(!await users.IsInRoleAsync(account,extra) && !(await users.AddToRoleAsync(account,extra)).Succeeded)throw new Exception("Role grant failed");
        await users.UpdateSecurityStampAsync(account);
        Console.WriteLine("Role added. Sign in again.");
        return;
    }
}
app.UseExceptionHandler("/Error");
app.Use(async (ctx,next) => {
    if (ctx.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip))
    { ctx.Response.StatusCode = 403; return; }
    ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
    ctx.Response.Headers["Content-Security-Policy"]="frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();


using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;
namespace TickVibe.Data;

public class SupportMail(IConfiguration config, ILogger<SupportMail> log) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        if (config["Smtp:Host"] is not {Length:>0} host || config["Smtp:From"] is not {Length:>0} sender)
        {
            log.LogWarning("SMTP is not configured. No account email sent.");
            return;
        }
        using var client=new SmtpClient(host,config.GetValue("Smtp:Port",587)){EnableSsl=true};
        if(config["Smtp:Username"] is { Length:>0 } name)
            client.Credentials=new NetworkCredential(name,config["Smtp:Password"]);
        using var message=new MailMessage(sender,email,subject,htmlMessage){IsBodyHtml=true};
        await client.SendMailAsync(message);
    }
}

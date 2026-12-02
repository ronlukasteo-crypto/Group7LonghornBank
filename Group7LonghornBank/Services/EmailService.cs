//Name: Heidi Thomas
//Date: 12/02/2026
//Description: Sends email through the team's shared Gmail account (Longhorn Bank, Team 7)

using System.Net;
using System.Net.Mail;

namespace Group7LonghornBank.Services
{
    //--HEIDI--
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(String strToEmail, String strSubject, String strBody)
        {
            //Spec: every email subject starts with the team number
            String strFullSubject = "Team 7: " + strSubject;

            try
            {
                String strFrom = _config["Email:Address"] ?? "";
                String strPassword = _config["Email:Password"] ?? "";

                // NOT FROM CLASS: SmtpClient sends mail through the team's shared Gmail account (needs a Gmail app password).
                using (SmtpClient client = new SmtpClient("smtp.gmail.com", 587))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(strFrom, strPassword);
                    MailMessage message = new MailMessage(strFrom, strToEmail, strFullSubject, strBody + "\n\nLonghorn Bank & Trust (Team 7)");
                    await client.SendMailAsync(message);
                }
            }
            catch (Exception ex)
            {
                //an email problem must never stop a banking action; log it for the developer
                Console.WriteLine("Email failed: " + ex.Message);
            }
        }
    }
}

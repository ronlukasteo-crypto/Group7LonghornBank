//Name: Heidi Thomas
//Date: 12/02/2026
//Description: Interface for sending email (Longhorn Bank, Team 7)

namespace Group7LonghornBank.Services
{
    //--HEIDI--
    //Implementation adds "Team 7: " to every subject and never throws
    public interface IEmailService
    {
        Task SendEmailAsync(String strToEmail, String strSubject, String strBody);
    }
}

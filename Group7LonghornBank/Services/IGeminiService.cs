//Name: Heidi Thomas
//Date: 12/02/2026
//Description: Interface for the Gemini AI service (Longhorn Bank, Team 7)

namespace Group7LonghornBank.Services
{
    //--HEIDI--
    //HW6 pattern: controllers depend on this interface, not on the class that calls Gemini
    public interface IGeminiService
    {
        Task<String> GetResponseAsync(String prompt);
    }
}

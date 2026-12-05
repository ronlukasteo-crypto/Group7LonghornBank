//Name: Heidi Thomas
//Date: 12/02/2026
//Description: Calls the Gemini API with HttpClient (HW6 pattern; Longhorn Bank, Team 7)

using System.Text;
using System.Text.Json;

namespace Group7LonghornBank.Services
{
    //--HEIDI--
    //HttpClient + IConfiguration, like HW6. The key comes from user-secrets / Azure configuration, never from code.
    public class GeminiService : IGeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        public GeminiService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        //sends one prompt and returns the text of the reply; throws on failure so the controller's
        //try/catch can show a friendly message (CLAUDE.md 4.14)
        public async Task<String> GetResponseAsync(String prompt)
        {
            String strApiKey = _config["Gemini:ApiKey"] ?? "";
            if (String.IsNullOrWhiteSpace(strApiKey))
            {
                throw new InvalidOperationException("Gemini:ApiKey is not configured.");
            }

            //model name can be overridden in configuration
            String strModel = _config["Gemini:Model"] ?? "gemini-3.5-flash-lite";
            String strUrl = "https://generativelanguage.googleapis.com/v1beta/models/" + strModel + ":generateContent";

            //request body: { "contents": [ { "parts": [ { "text": "..." } ] } ] }
            var body = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
            String strJson = JsonSerializer.Serialize(body);

            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, strUrl))
            {
                //key goes in a header so it never appears in a URL or log
                request.Headers.Add("x-goog-api-key", strApiKey);
                request.Content = new StringContent(strJson, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await _httpClient.SendAsync(request);
                String strResponse = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode == false)
                {
                    throw new HttpRequestException("Gemini returned status " + (Int32)response.StatusCode);
                }

                //reply text is at candidates[0].content.parts[0].text
                using (JsonDocument doc = JsonDocument.Parse(strResponse))
                {
                    JsonElement root = doc.RootElement;
                    if (root.TryGetProperty("candidates", out JsonElement candidates) && candidates.GetArrayLength() > 0)
                    {
                        JsonElement content = candidates[0].GetProperty("content");
                        JsonElement parts = content.GetProperty("parts");
                        if (parts.GetArrayLength() > 0 && parts[0].TryGetProperty("text", out JsonElement text))
                        {
                            return text.GetString() ?? "";
                        }
                    }
                }
            }

            //blocked or empty answer: callers treat an empty string as a failure
            return "";
        }
    }
}

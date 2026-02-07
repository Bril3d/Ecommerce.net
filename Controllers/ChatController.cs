using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers;

public class ChatController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly Ecommerce.Data.EcommerceDbContext _context;

    public ChatController(IConfiguration configuration, Ecommerce.Data.EcommerceDbContext context)
    {
        _configuration = configuration;
        _context = context;
        _httpClient = new HttpClient();
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        var baseUrl = _configuration["Gemini:Url"];

        if (string.IsNullOrEmpty(apiKey))
        {
            return Json(new { response = "Please configure your Gemini API Key in appsettings.json to use the AI assistant." });
        }

        try
        {
            // 1. Fetch available products from database
            var products = await _context.Products.ToListAsync();
            
            // 2. Build product context string
            var productContext = new StringBuilder();
            productContext.AppendLine("You are a helpful sales assistant for EcoStore. You ONLY sell the following items:");
            foreach (var p in products)
            {
                productContext.AppendLine($"- {p.Name}: ${p.Price} ({p.Description})");
            }
            productContext.AppendLine("If a user asks about a product NOT in this list, politely explain that we do not carry it. Do not invent products.");
            productContext.AppendLine($"User Question: {request.Message}");

            var url = $"{baseUrl}?key={apiKey}";
            
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = productContext.ToString() }
                        }
                    }
                }
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var responseString = await response.Content.ReadAsStringAsync();
            var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseString);

            var aiText = geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text 
                         ?? "I'm sorry, I couldn't understand that.";

            return Json(new { response = aiText });
        }
        catch (Exception ex)
        {
            return Json(new { response = "Sorry, I'm having trouble connecting to the AI brain right now." });
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; }
    }

    // Gemini Response Models
    public class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<Candidate> Candidates { get; set; }
    }

    public class Candidate
    {
        [JsonPropertyName("content")]
        public Content Content { get; set; }
    }

    public class Content
    {
        [JsonPropertyName("parts")]
        public List<Part> Parts { get; set; }
    }

    public class Part
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }
    }
}

using System.Text;
using System.Text.Json;
using AssessmentService.DTOs;

namespace AssessmentService.Services;

public class GeminiService : IGeminiService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<GeminiService> _logger;

    public GeminiService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiService> logger)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"] ?? string.Empty;
        _logger = logger;
    }

    public async Task<List<CreateQuestionRequest>> GenerateMultipleChoiceQuestionsAsync(string role, string skills, int count, Guid topicId)
    {
        if (string.IsNullOrEmpty(_apiKey) || _apiKey == "YOUR_GEMINI_API_KEY_HERE")
        {
            _logger.LogWarning("Gemini API Key is missing or invalid. Returning dummy questions.");
            return GenerateDummyQuestions(count, topicId);
        }

        var prompt = $"Generate {count} distinct technical multiple-choice questions for someone applying for a '{role}' position with skills in '{skills}'. \n" +
                     "Return the result as a raw JSON array of objects. \n" +
                     "Each object must have: \n" +
                     "1. \"text\": The question text.\n" +
                     "2. \"options\": An array of 4 objects. Each option object must have \"text\" and \"isCorrect\" (boolean).\n" +
                     "Exactly one option must be correct. \n" +
                     "Ensure the output is ONLY the JSON array, no preamble, no markdown formatting.";

        _logger.LogInformation("Calling Gemini for {Role} questions...", role);
        var result = await CallGeminiAsync(prompt);
        _logger.LogInformation("Gemini raw response preview: {Preview}", result.Length > 100 ? result.Substring(0, 100) : result);

        try
        {
            var cleanResult = result.Trim();
            int firstBracket = cleanResult.IndexOf('[');
            int lastBracket = cleanResult.LastIndexOf(']');
            
            if (firstBracket >= 0 && lastBracket > firstBracket)
            {
                cleanResult = cleanResult.Substring(firstBracket, lastBracket - firstBracket + 1);
            }

            var questionsRaw = JsonSerializer.Deserialize<List<GenQuestionModel>>(cleanResult, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            
            if (questionsRaw != null && questionsRaw.Count > 0)
            {
                _logger.LogInformation("Successfully generated {Count} questions from Gemini.", questionsRaw.Count);
                return questionsRaw.Select(q => new CreateQuestionRequest
                {
                    TopicId = topicId,
                    Text = q.Text,
                    DifficultyLevel = 2,
                    Options = q.Options.Select(o => new CreateOptionRequest
                    {
                        Text = o.Text,
                        IsCorrect = o.IsCorrect
                    }).ToList()
                }).ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response for MCQ questions. Raw: {RawResult}", result);
            throw new Exception("Failed to generate valid technical questions via AI. Please try again.");
        }

        throw new Exception("Gemini returned an empty or invalid response.");
    }

    private List<CreateQuestionRequest> GenerateDummyQuestions(int count, Guid topicId)
    {
        return Enumerable.Range(1, count).Select(i => new CreateQuestionRequest
        {
            TopicId = topicId,
            Text = $"Generated Question {i}?",
            DifficultyLevel = 2,
            Options = new List<CreateOptionRequest>
            {
                new CreateOptionRequest { Text = "Correct Answer", IsCorrect = true },
                new CreateOptionRequest { Text = "Wrong Answer 1", IsCorrect = false },
                new CreateOptionRequest { Text = "Wrong Answer 2", IsCorrect = false },
                new CreateOptionRequest { Text = "Wrong Answer 3", IsCorrect = false }
            }
        }).ToList();
    }

    private async Task<string> CallGeminiAsync(string prompt)
    {
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";
        
        var requestBody = new

        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };

        var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync(url, content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Gemini API call failed: {StatusCode} {Error}", response.StatusCode, error);
            return string.Empty;
        }

        var jsonStr = await response.Content.ReadAsStringAsync();
        using var jsonDoc = JsonDocument.Parse(jsonStr);
        var root = jsonDoc.RootElement;
        
        try 
        {
            var text = root.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            return text ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract text from Gemini response.");
            return string.Empty;
        }
    }

    private class GenQuestionModel
    {
        public string Text { get; set; } = string.Empty;
        public List<GenOptionModel> Options { get; set; } = new();
    }

    private class GenOptionModel
    {
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}

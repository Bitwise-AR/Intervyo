using System.Text;
using System.Text.Json;
using InterviewService.DTOs;

namespace InterviewService.Services;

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

    public async Task<List<CreateInterviewQuestionRequest>> GenerateMockQuestionsAsync(string topicName, int count = 3)
    {
        if (string.IsNullOrEmpty(_apiKey) || _apiKey == "YOUR_GEMINI_API_KEY_HERE")
        {
            _logger.LogWarning("Gemini API Key is missing or invalid. Returning dummy questions.");
            return Enumerable.Range(1, count).Select(i => new CreateInterviewQuestionRequest { QuestionText = $"Mock Question {i} for {topicName}", OrderIndex = i - 1 }).ToList();
        }

        var prompt = $"Generate {count} technical interview questions for the topic: {topicName}. Output EXACTLY a JSON array of strings, e.g. [\"question 1\", \"question 2\", \"question 3\"]. No markdown formatting outside of the JSON.";
        var result = await CallGeminiAsync(prompt);

        try
        {
            // Try parsing JSON list
            var cleanResult = result.Replace("```json", "").Replace("```", "").Trim();
            var questionsRaw = JsonSerializer.Deserialize<List<string>>(cleanResult);
            if (questionsRaw != null)
            {
                return questionsRaw.Select((q, i) => new CreateInterviewQuestionRequest { QuestionText = q, OrderIndex = i }).ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response for questions. Raw: {RawResult}", result);
        }

        return Enumerable.Range(1, count).Select(i => new CreateInterviewQuestionRequest { QuestionText = $"Generated Question {i} for {topicName}", OrderIndex = i - 1 }).ToList();
    }

    public async Task<List<CreateInterviewQuestionRequest>> GenerateCustomQuestionsAsync(string role, string resumeText, int count = 5)
    {
        if (string.IsNullOrEmpty(_apiKey) || _apiKey == "YOUR_GEMINI_API_KEY_HERE")
        {
            _logger.LogWarning("Gemini API Key is missing or invalid. Returning dummy questions.");
            return Enumerable.Range(1, count).Select(i => new CreateInterviewQuestionRequest { QuestionText = $"Mock Question {i} for {role}", OrderIndex = i - 1 }).ToList();
        }

        var prompt = $"You are an expert technical interviewer. Generate {count} open-ended technical interview questions for a candidate applying for the role: '{role}'. \n" +
                     $"Consider the following resume/profile context to tailor the questions: \n\n" +
                     $"{resumeText} \n\n" +
                     "Do NOT generate multiple choice questions. Generate open-ended questions suitable for a verbal interview. \n" +
                     "Output EXACTLY a JSON array of strings, e.g. [\"question 1\", \"question 2\", ...]. No markdown formatting outside of the JSON.";

        _logger.LogInformation("Calling Gemini for custom {Role} questions...", role);
        var result = await CallGeminiAsync(prompt);

        try
        {
            var cleanResult = result.Replace("```json", "").Replace("```", "").Trim();
            var questionsRaw = JsonSerializer.Deserialize<List<string>>(cleanResult);
            if (questionsRaw != null)
            {
                _logger.LogInformation("Successfully generated {Count} custom questions from Gemini.", questionsRaw.Count);
                return questionsRaw.Select((q, i) => new CreateInterviewQuestionRequest { QuestionText = q, OrderIndex = i }).ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response for custom questions. Raw: {RawResult}", result);
        }

        return Enumerable.Range(1, count).Select(i => new CreateInterviewQuestionRequest { QuestionText = $"Generated Question {i} for {role}", OrderIndex = i - 1 }).ToList();
    }

    public async Task<string> GenerateFeedbackAsync(string topicName, List<InterviewQuestionDto> questions, List<InterviewResponseDto> responses)
    {
        if (string.IsNullOrEmpty(_apiKey) || _apiKey == "YOUR_GEMINI_API_KEY_HERE")
        {
            return "Automated Feedback: Overall, a good attempt. Make sure to cover edge cases next time.";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Provide encouraging but technical feedback for a candidate who had an interview on {topicName}. Here are the questions and their answers:");
        foreach (var q in questions.OrderBy(x => x.OrderIndex))
        {
            var r = responses.FirstOrDefault(x => x.QuestionId == q.Id);
            sb.AppendLine($"Q: {q.QuestionText}");
            sb.AppendLine($"A: {(r != null ? r.ResponseText : "No answer provided")}");
            sb.AppendLine();
        }
        sb.AppendLine("Please keep it short, 2-3 sentences. Output raw text (no markdown format blocks).");

        return await CallGeminiAsync(sb.ToString());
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
}

using System.ClientModel;
using System.Text.Json;
using ImageRecognitionApp.Models;
using OpenAI;
using OpenAI.Chat;

namespace ImageRecognitionApp.Services;

public interface IImageRecognitionService
{
    Task<RecognitionResult> AnalyzeImageAsync(Stream imageStream, string contentType, string fileName);
}

public class ImageRecognitionService : IImageRecognitionService
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<ImageRecognitionService> _logger;

    private const string SystemPrompt =
        "You are an expert image analysis AI. Analyze the provided image and return ONLY a valid JSON object " +
        "(no markdown, no code fences, no extra text) with exactly this structure:\n" +
        "{\n" +
        "  \"scene\": \"<one-sentence scene summary>\",\n" +
        "  \"objects\": [{\"name\": \"<object name>\", \"confidence\": \"<high|medium|low>\"}],\n" +
        "  \"colors\": [\"<dominant color 1>\", \"<dominant color 2>\"],\n" +
        "  \"mood\": \"<emotional tone or atmosphere>\",\n" +
        "  \"details\": \"<2-3 sentence rich description including composition, lighting, and any notable details>\"\n" +
        "}\n" +
        "List up to 15 objects. Be concise but accurate.";

    public ImageRecognitionService(IConfiguration configuration, ILogger<ImageRecognitionService> logger)
    {
        _logger = logger;
        var apiKey = configuration["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("OpenAI:ApiKey is not configured. Add it to appsettings.json or user secrets.");

        var baseUrl = configuration["OpenAI:BaseUrl"];
        var credential = new ApiKeyCredential(apiKey);
        var options = string.IsNullOrWhiteSpace(baseUrl)
            ? null
            : new OpenAIClientOptions { Endpoint = new Uri(baseUrl) };

        var model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
        var client = options is null ? new OpenAIClient(credential) : new OpenAIClient(credential, options);
        _chatClient = client.GetChatClient(model);
    }

    public async Task<RecognitionResult> AnalyzeImageAsync(Stream imageStream, string contentType, string fileName)
    {
        try
        {
            using var ms = new MemoryStream();
            await imageStream.CopyToAsync(ms);
            var imageBytes = ms.ToArray();
            var imageData = BinaryData.FromBytes(imageBytes);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(SystemPrompt),
                new UserChatMessage(
                    ChatMessageContentPart.CreateTextPart("Please analyze this image and return the JSON as instructed."),
                    ChatMessageContentPart.CreateImagePart(imageData, contentType)
                )
            };

            // Retry up to 4 times with exponential backoff for rate-limit (429) errors
            const int maxAttempts = 4;
            int delayMs = 15000; // Gemini free tier resets every ~60s; start at 15s
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var completion = await _chatClient.CompleteChatAsync(messages);
                    var rawJson = completion.Value.Content[0].Text?.Trim() ?? string.Empty;
                    _logger.LogInformation("Response for {File} (attempt {Attempt}): {Json}", fileName, attempt, rawJson);
                    return ParseResponse(rawJson);
                }
                catch (ClientResultException ex) when ((int)ex.Status == 429 && attempt < maxAttempts)
                {
                    _logger.LogWarning("Rate limited (429) on attempt {Attempt} for {File}. Retrying in {Delay}ms\u2026", attempt, fileName, delayMs);
                    await Task.Delay(delayMs);
                    delayMs *= 2; // exponential backoff: 15s → 30s → 60s
                }
            }

            // Final attempt without catching 429 — let it fall through to outer catch
            var finalCompletion = await _chatClient.CompleteChatAsync(messages);
            var finalJson = finalCompletion.Value.Content[0].Text?.Trim() ?? string.Empty;
            return ParseResponse(finalJson);
        }
        catch (ClientResultException ex) when ((int)ex.Status == 429)
        {
            _logger.LogWarning("Rate limit exhausted for {File}", fileName);
            return new RecognitionResult
            {
                ErrorMessage = "Rate limit reached (429). Retried with 15s/30s/60s backoff but the Gemini free tier quota is still exhausted. Please wait ~2 minutes and try again."
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing image {File}", fileName);
            return new RecognitionResult { ErrorMessage = ex.Message };
        }
    }

    private static RecognitionResult ParseResponse(string json)
    {
        try
        {
            // Strip optional markdown code fences just in case the model adds them
            var cleaned = json
                .TrimStart('`', '\n', '\r', ' ')
                .TrimEnd('`', '\n', '\r', ' ');

            if (cleaned.StartsWith("json", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned[4..].TrimStart();

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<RecognitionResult>(cleaned, options);
            if (result is null)
                return new RecognitionResult { ErrorMessage = "Could not parse AI response." };

            result.AnalyzedAt = DateTime.UtcNow;
            return result;
        }
        catch (JsonException ex)
        {
            return new RecognitionResult
            {
                ErrorMessage = $"Response parsing error: {ex.Message}",
                Details = json
            };
        }
    }
}

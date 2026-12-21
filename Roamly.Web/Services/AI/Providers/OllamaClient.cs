using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace Roamly.Web.Services.AI;

public sealed class OllamaClient(HttpClient http, IConfiguration settings, ILogger<OllamaClient> logger)
{
    private static readonly JsonSerializerOptions ModelDataJson = new(JsonSerializerOptions.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Model => settings["Ollama:Model"] ?? "qwen3.5:9b";

    public async Task<T?> GenerateAsync<T>(string instructions, object data, int outputLimit, CancellationToken ct) where T : class
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/chat", new
            {
                model = Model, stream = false, think = false, format = "json",
                messages = new[]
                {
                    new { role = "system", content = instructions },
                    new { role = "user", content = JsonSerializer.Serialize(data, ModelDataJson) }
                },
                options = new { temperature = 0.15, num_ctx = 4096, num_predict = outputLimit }
            }, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Ollama returned HTTP {Status}.", (int)response.StatusCode);
                return null;
            }
            var reply = await response.Content.ReadFromJsonAsync<ChatReply>(cancellationToken: ct);
            return reply?.Message?.Content is { Length: > 0 and <= 32000 } content
                ? JsonSerializer.Deserialize<T>(content, JsonSerializerOptions.Web) : null;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            logger.LogWarning("Ollama request failed ({Type}).", ex.GetType().Name);
            return null;
        }
    }

    private sealed record ChatReply(ChatMessage? Message);
    private sealed record ChatMessage(string? Content);
}

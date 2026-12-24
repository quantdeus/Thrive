using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace QuantDeusOpenRouter;

/// <summary>
///   Sends bounded chat-completion requests to OpenRouter and returns the routed model metadata.
/// </summary>
internal static class OpenRouterClient
{
    private const string ENDPOINT = "https://openrouter.ai/api/v1/chat/completions";

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(75),
    };

    public static async Task<OpenRouterReply> CompleteAsync(
        string apiKey,
        string model,
        string systemPrompt,
        string userPrompt,
        int maxTokens,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("An OpenRouter API key is required.", nameof(apiKey));

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("A model ID is required.", nameof(model));

        var requestBody = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt },
            },
            max_tokens = Math.Clamp(maxTokens, 64, 1800),
            stream = false,
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, ENDPOINT);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-OpenRouter-Metadata", "enabled");
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        using var response = await Client.SendAsync(
            request,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = ExtractError(responseBody);
            throw new InvalidOperationException(
                $"OpenRouter returned HTTP {(int)response.StatusCode}: {detail}");
        }

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        if (!root.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("OpenRouter returned no completion choices.");
        }

        var message = choices[0].GetProperty("message");
        if (!message.TryGetProperty("content", out var content))
            throw new InvalidOperationException("OpenRouter response did not contain message content.");

        var text = ReadContent(content);
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("OpenRouter returned an empty response.");

        var routedModel = root.TryGetProperty("model", out var modelElement)
            ? modelElement.GetString() ?? model
            : model;

        int? promptTokens = null;
        int? completionTokens = null;
        if (root.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("prompt_tokens", out var prompt))
                promptTokens = prompt.GetInt32();

            if (usage.TryGetProperty("completion_tokens", out var completion))
                completionTokens = completion.GetInt32();
        }

        return new OpenRouterReply(text, routedModel, promptTokens, completionTokens);
    }

    private static string ReadContent(JsonElement content)
    {
        if (content.ValueKind == JsonValueKind.String)
            return content.GetString() ?? string.Empty;

        if (content.ValueKind != JsonValueKind.Array)
            return content.ToString();

        var builder = new StringBuilder();
        foreach (var part in content.EnumerateArray())
        {
            if (part.ValueKind == JsonValueKind.Object &&
                part.TryGetProperty("text", out var textPart))
            {
                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(textPart.GetString() ?? textPart.ToString());
            }
        }

        return builder.ToString();
    }

    private static string ExtractError(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? error.ToString();
            }
        }
        catch (JsonException)
        {
            // The service may return a non-JSON error page.
        }

        return responseBody.Length <= 700 ? responseBody : responseBody[..700];
    }
}

internal sealed record OpenRouterReply(
    string Content,
    string RoutedModel,
    int? PromptTokens,
    int? CompletionTokens);

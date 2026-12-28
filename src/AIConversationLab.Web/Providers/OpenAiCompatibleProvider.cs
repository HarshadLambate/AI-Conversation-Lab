using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AIConversationLab.Web.Agents;
using AIConversationLab.Web.Conversations;
using Microsoft.Extensions.Options;

namespace AIConversationLab.Web.Providers;

public sealed class OpenAiCompatibleProvider(HttpClient http, IOptions<ProviderOptions> options) : IAgentProvider
{
    public async Task<ProviderReply> GenerateAsync(AgentDefinition agent, string topic,
        IReadOnlyList<ConversationMessage> history, string initialPrompt, CancellationToken ct)
    {
        var config = options.Value.OpenAI;
        if (string.IsNullOrWhiteSpace(config.ApiKey)) throw new InvalidOperationException("Configure Providers:OpenAI:ApiKey.");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(config.BaseUrl), "chat/completions"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);
        var messages = new List<object> { new { role = "system", content = agent.SystemPrompt }, new { role = "user", content = $"Discussion topic: {topic}\n\nOpening prompt: {initialPrompt}" } };
        foreach (var item in history)
            messages.Add(new { role = item.AgentId == agent.Id ? "assistant" : "user", content = $"[{item.AgentName}]: {item.Content}" });
        request.Content = JsonContent.Create(new { model = agent.Model, messages, temperature = 0.7 });
        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException($"OpenAI-compatible API returned {(int)response.StatusCode}: {body}");
        using var doc = JsonDocument.Parse(body);
        var text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        int? input = null, output = null;
        if (doc.RootElement.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("prompt_tokens", out var p)) input = p.GetInt32();
            if (usage.TryGetProperty("completion_tokens", out var c)) output = c.GetInt32();
        }
        return new ProviderReply(text, input, output);
    }
}

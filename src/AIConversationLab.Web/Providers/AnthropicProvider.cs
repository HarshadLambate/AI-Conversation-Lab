using System.Net.Http.Json;
using System.Text.Json;
using AIConversationLab.Web.Agents;
using AIConversationLab.Web.Conversations;
using Microsoft.Extensions.Options;

namespace AIConversationLab.Web.Providers;

public sealed class AnthropicProvider(HttpClient http, IOptions<ProviderOptions> options) : IAgentProvider
{
    public async Task<ProviderReply> GenerateAsync(AgentDefinition agent, string topic,
        IReadOnlyList<ConversationMessage> history, string initialPrompt, CancellationToken ct)
    {
        var config = options.Value.Anthropic;
        if (string.IsNullOrWhiteSpace(config.ApiKey)) throw new InvalidOperationException("Configure Providers:Anthropic:ApiKey.");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(config.BaseUrl), "v1/messages"));
        request.Headers.Add("x-api-key", config.ApiKey);
        request.Headers.Add("anthropic-version", config.ApiVersion);
        var messages = new List<object> { new { role = "user", content = $"Discussion topic: {topic}\n\nOpening prompt: {initialPrompt}" } };
        foreach (var item in history)
            messages.Add(new { role = item.AgentId == agent.Id ? "assistant" : "user", content = $"[{item.AgentName}]: {item.Content}" });
        request.Content = JsonContent.Create(new { model = agent.Model, max_tokens = 2048, system = agent.SystemPrompt, messages });
        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException($"Anthropic API returned {(int)response.StatusCode}: {body}");
        using var doc = JsonDocument.Parse(body);
        var text = string.Concat(doc.RootElement.GetProperty("content").EnumerateArray()
            .Where(x => x.TryGetProperty("type", out var type) && type.GetString() == "text")
            .Select(x => x.GetProperty("text").GetString()));
        int? input = doc.RootElement.TryGetProperty("usage", out var usage) && usage.TryGetProperty("input_tokens", out var i) ? i.GetInt32() : null;
        int? output = doc.RootElement.TryGetProperty("usage", out usage) && usage.TryGetProperty("output_tokens", out var o) ? o.GetInt32() : null;
        return new ProviderReply(text, input, output);
    }
}

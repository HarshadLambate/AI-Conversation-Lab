using AIConversationLab.Web.Agents;
using AIConversationLab.Web.Conversations;

namespace AIConversationLab.Web.Providers;

public sealed record ProviderReply(string Text, int? InputTokens = null, int? OutputTokens = null);

public interface IAgentProvider
{
    Task<ProviderReply> GenerateAsync(AgentDefinition agent, string topic,
        IReadOnlyList<ConversationMessage> history, string initialPrompt, CancellationToken ct);
}

public interface IAgentProviderFactory
{
    IAgentProvider Create(string provider);
}

public sealed class ProviderOptions
{
    public OpenAiOptions OpenAI { get; set; } = new();
    public AnthropicOptions Anthropic { get; set; } = new();
}
public sealed class OpenAiOptions
{
    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";
    public string ApiKey { get; set; } = "";
}
public sealed class AnthropicOptions
{
    public string BaseUrl { get; set; } = "https://api.anthropic.com/";
    public string ApiKey { get; set; } = "";
    public string ApiVersion { get; set; } = "2023-06-01";
}

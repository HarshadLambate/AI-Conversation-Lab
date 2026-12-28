namespace AIConversationLab.Web.Providers;

public sealed class AgentProviderFactory(
    OpenAiCompatibleProvider openAi,
    AnthropicProvider anthropic) : IAgentProviderFactory
{
    public IAgentProvider Create(string provider) => provider.Trim().ToLowerInvariant() switch
    {
        "openai" or "openai-compatible" => openAi,
        "anthropic" or "claude" => anthropic,
        _ => throw new InvalidOperationException($"Unsupported provider '{provider}'. Add an adapter to support it.")
    };
}

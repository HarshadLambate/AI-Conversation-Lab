using AIConversationLab.Web.Agents;

namespace AIConversationLab.Web.Conversations;

public sealed class Conversation
{
    public required string Id { get; init; }
    public required string Topic { get; init; }
    public required string InitialPrompt { get; init; }
    public required List<AgentDefinition> Agents { get; init; }
    public required int MaxRounds { get; init; }
    public string Status { get; set; } = "Created";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ConversationMessage> Messages { get; init; } = [];

    public static Conversation Create(CreateConversationRequest request) => new()
    {
        Id = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..24],
        Topic = request.Topic.Trim(),
        InitialPrompt = request.InitialPrompt.Trim(),
        Agents = request.Agents,
        MaxRounds = request.MaxRounds
    };
}

public sealed class ConversationMessage
{
    public required string AgentId { get; init; }
    public required string AgentName { get; init; }
    public required int Round { get; init; }
    public required string Content { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }
    public long? DurationMs { get; init; }
}

public sealed record CreateConversationRequest(
    string Topic,
    string InitialPrompt,
    List<AgentDefinition> Agents,
    int MaxRounds = 5);

public sealed record ConversationListItem(string Id, string Topic, string Status, DateTimeOffset CreatedAt, int MessageCount);

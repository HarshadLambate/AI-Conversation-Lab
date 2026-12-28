namespace AIConversationLab.Web.Agents;

public sealed record AgentDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Provider { get; init; }
    public required string Model { get; init; }
    public required string SystemPrompt { get; init; }
}

using AIConversationLab.Web.Conversations;

namespace AIConversationLab.Web.Storage;

public sealed class StorageOptions { public string RootPath { get; set; } = "conversations"; }
public interface IConversationStore
{
    Task SaveAsync(Conversation conversation, CancellationToken ct = default);
    Task<Conversation?> GetAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<ConversationListItem>> ListAsync(CancellationToken ct = default);
}
public interface ITranscriptWriter { Task WriteAsync(Conversation conversation, CancellationToken ct = default); }

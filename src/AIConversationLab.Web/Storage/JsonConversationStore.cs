using System.Text.Json;
using System.Text.Json.Serialization;
using AIConversationLab.Web.Conversations;
using Microsoft.Extensions.Options;

namespace AIConversationLab.Web.Storage;

public sealed class JsonConversationStore(IOptions<StorageOptions> options, IWebHostEnvironment environment) : IConversationStore
{
    private readonly string _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.RootPath));
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private string Folder(string id) => Path.Combine(_root, DateTime.UtcNow.Year.ToString(), $"conversation-{id}");
    private string FindFile(string id) => Directory.Exists(_root)
        ? Directory.GetFiles(_root, "conversation.json", SearchOption.AllDirectories).FirstOrDefault(p => Path.GetDirectoryName(p)?.EndsWith($"conversation-{id}", StringComparison.OrdinalIgnoreCase) == true) ?? Path.Combine(Folder(id), "conversation.json")
        : Path.Combine(Folder(id), "conversation.json");

    public async Task SaveAsync(Conversation conversation, CancellationToken ct = default)
    {
        var path = FindFile(conversation.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp)) await JsonSerializer.SerializeAsync(stream, conversation, JsonOptions, ct);
        File.Move(temp, path, true);
    }
    public async Task<Conversation?> GetAsync(string id, CancellationToken ct = default)
    {
        var path = FindFile(id);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<Conversation>(stream, JsonOptions, ct);
    }
    public async Task<IReadOnlyList<ConversationListItem>> ListAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(_root)) return [];
        var result = new List<ConversationListItem>();
        foreach (var file in Directory.GetFiles(_root, "conversation.json", SearchOption.AllDirectories))
        {
            await using var stream = File.OpenRead(file);
            var item = await JsonSerializer.DeserializeAsync<Conversation>(stream, JsonOptions, ct);
            if (item is not null) result.Add(new(item.Id, item.Topic, item.Status, item.CreatedAt, item.Messages.Count));
        }
        return result.OrderByDescending(x => x.CreatedAt).ToArray();
    }
}

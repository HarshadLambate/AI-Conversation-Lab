using System.Text;
using AIConversationLab.Web.Conversations;
using Microsoft.Extensions.Options;

namespace AIConversationLab.Web.Storage;

public sealed class MarkdownTranscriptWriter(IOptions<StorageOptions> options, IWebHostEnvironment environment) : ITranscriptWriter
{
    private readonly string _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.RootPath));
    public async Task WriteAsync(Conversation c, CancellationToken ct = default)
    {
        var folder = Directory.GetDirectories(_root, $"conversation-{c.Id}", SearchOption.AllDirectories).FirstOrDefault();
        folder ??= Path.Combine(_root, c.CreatedAt.UtcDateTime.Year.ToString(), $"conversation-{c.Id}");
        Directory.CreateDirectory(folder);
        var sb = new StringBuilder();
        sb.AppendLine($"# {c.Topic}").AppendLine();
        sb.AppendLine($"- Conversation ID: `{c.Id}`").AppendLine($"- Status: **{c.Status}**").AppendLine($"- Started: {c.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC").AppendLine($"- Rounds configured: {c.MaxRounds}").AppendLine();
        sb.AppendLine("## Participants").AppendLine();
        foreach (var a in c.Agents) sb.AppendLine($"- **{a.Name}** — {a.Provider} / `{a.Model}`");
        sb.AppendLine().AppendLine("## Initial question").AppendLine().AppendLine(c.InitialPrompt).AppendLine();
        sb.AppendLine("---").AppendLine();
        foreach (var m in c.Messages)
        {
            sb.AppendLine($"## {m.AgentName} — Round {m.Round}").AppendLine();
            sb.AppendLine(m.Content).AppendLine();
            sb.AppendLine($"<sub>{m.Timestamp:yyyy-MM-dd HH:mm:ss} UTC</sub>").AppendLine();
            sb.AppendLine("---").AppendLine();
        }
        await File.WriteAllTextAsync(Path.Combine(folder, "conversation.md"), sb.ToString(), new UTF8Encoding(false), ct);
    }
}

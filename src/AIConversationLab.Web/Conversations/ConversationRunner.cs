using System.Collections.Concurrent;
using AIConversationLab.Web.Providers;
using AIConversationLab.Web.Storage;

namespace AIConversationLab.Web.Conversations;

public sealed class ConversationRunner(
    IConversationStore store,
    ITranscriptWriter transcript,
    IAgentProviderFactory providers,
    ILogger<ConversationRunner> logger) : BackgroundService
{
    private readonly ConcurrentQueue<string> _queue = new();
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _stops = new();
    private readonly ConcurrentDictionary<string, ManualResetEventSlim> _pauses = new();
    private readonly SemaphoreSlim _signal = new(0);

    public bool TryStart(string id)
    {
        if (_stops.ContainsKey(id)) return false;
        _stops[id] = new CancellationTokenSource();
        _pauses[id] = new ManualResetEventSlim(true);
        _queue.Enqueue(id); _signal.Release(); return true;
    }
    public bool RequestStop(string id) => _stops.TryGetValue(id, out var cts) && Cancel(cts);
    private static bool Cancel(CancellationTokenSource cts) { cts.Cancel(); return true; }
    public bool RequestPause(string id) { if (!_pauses.TryGetValue(id, out var gate)) return false; gate.Reset(); return true; }
    public bool RequestResume(string id) { if (!_pauses.TryGetValue(id, out var gate)) return false; gate.Set(); return true; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await _signal.WaitAsync(stoppingToken);
            if (!_queue.TryDequeue(out var id) || !_stops.TryGetValue(id, out var cts)) continue;
            try { await RunAsync(id, cts.Token, stoppingToken); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { logger.LogError(ex, "Conversation {ConversationId} failed", id); }
            finally { _stops.TryRemove(id, out _); if (_pauses.TryRemove(id, out var gate)) gate.Dispose(); cts.Dispose(); }
        }
    }

    private async Task RunAsync(string id, CancellationToken ct, CancellationToken appCt)
    {
        var c = await store.GetAsync(id, ct) ?? throw new InvalidOperationException("Conversation not found.");
        c.Status = "Running"; await Persist(c, ct);
        try
        {
            for (var round = 1; round <= c.MaxRounds; round++)
            foreach (var agent in c.Agents)
            {
                ct.ThrowIfCancellationRequested();
                if (_pauses.TryGetValue(id, out var gate)) gate.Wait(ct);
                var provider = providers.Create(agent.Provider);
                var started = System.Diagnostics.Stopwatch.StartNew();
                var reply = await provider.GenerateAsync(agent, c.Topic, c.Messages, c.InitialPrompt, ct);
                started.Stop();
                c.Messages.Add(new ConversationMessage { AgentId = agent.Id, AgentName = agent.Name, Round = round,
                    Content = reply.Text, InputTokens = reply.InputTokens, OutputTokens = reply.OutputTokens, DurationMs = started.ElapsedMilliseconds });
                c.UpdatedAt = DateTimeOffset.UtcNow;
                await Persist(c, ct); // save after every completed model turn
            }
            c.Status = "Completed";
        }
        catch (OperationCanceledException) { c.Status = "Stopped"; throw; }
        catch (Exception ex) { c.Status = "Failed"; c.Messages.Add(new ConversationMessage { AgentId = "system", AgentName = "System", Round = c.Messages.Count == 0 ? 1 : c.Messages[^1].Round, Content = $"ERROR: {ex.Message}" }); throw; }
        finally { c.UpdatedAt = DateTimeOffset.UtcNow; await Persist(c, CancellationToken.None); }
    }
    private async Task Persist(Conversation c, CancellationToken ct) { await store.SaveAsync(c, ct); await transcript.WriteAsync(c, ct); }
}

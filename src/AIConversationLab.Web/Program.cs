using AIConversationLab.Web.Agents;
using AIConversationLab.Web.Conversations;
using AIConversationLab.Web.Providers;
using AIConversationLab.Web.Storage;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<ProviderOptions>(builder.Configuration.GetSection("Providers"));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddHttpClient<OpenAiCompatibleProvider>();
builder.Services.AddHttpClient<AnthropicProvider>();
builder.Services.AddSingleton<IConversationStore, JsonConversationStore>();
builder.Services.AddSingleton<ITranscriptWriter, MarkdownTranscriptWriter>();
builder.Services.AddSingleton<IAgentProviderFactory, AgentProviderFactory>();
builder.Services.AddSingleton<ConversationRunner>();
builder.Services.AddHostedService<ConversationRunner>(sp => sp.GetRequiredService<ConversationRunner>());
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", app = "AI Conversation Lab" }));
app.MapGet("/api/conversations", async (IConversationStore store, CancellationToken ct) =>
    Results.Ok(await store.ListAsync(ct)));
app.MapGet("/api/conversations/{id}", async (string id, IConversationStore store, CancellationToken ct) =>
{
    var conversation = await store.GetAsync(id, ct);
    return conversation is null ? Results.NotFound() : Results.Ok(conversation);
});
app.MapPost("/api/conversations", async (CreateConversationRequest request, IConversationStore store, ITranscriptWriter transcript, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Topic) || string.IsNullOrWhiteSpace(request.InitialPrompt))
        return Results.BadRequest(new { error = "Topic and initial prompt are required." });
    if (request.Agents.Count < 2)
        return Results.BadRequest(new { error = "Configure at least two agents." });
    if (request.MaxRounds is < 1 or > 100)
        return Results.BadRequest(new { error = "MaxRounds must be between 1 and 100." });

    var conversation = Conversation.Create(request);
    await store.SaveAsync(conversation, ct);
    await transcript.WriteAsync(conversation, ct);
    return Results.Created($"/api/conversations/{conversation.Id}", conversation);
});
app.MapPost("/api/conversations/{id}/start", async (string id, IConversationStore store, ConversationRunner runner, CancellationToken ct) =>
{
    var conversation = await store.GetAsync(id, ct);
    if (conversation is null) return Results.NotFound();
    if (!runner.TryStart(id)) return Results.Conflict(new { error = "Conversation is already running or queued." });
    return Results.Accepted($"/api/conversations/{id}", new { id, status = "queued" });
});
app.MapPost("/api/conversations/{id}/stop", (string id, ConversationRunner runner) =>
    runner.RequestStop(id) ? Results.Ok(new { status = "stop requested" }) : Results.NotFound());
app.MapPost("/api/conversations/{id}/pause", (string id, ConversationRunner runner) =>
    runner.RequestPause(id) ? Results.Ok(new { status = "pause requested" }) : Results.NotFound());
app.MapPost("/api/conversations/{id}/resume", (string id, ConversationRunner runner) =>
    runner.RequestResume(id) ? Results.Ok(new { status = "resume requested" }) : Results.NotFound());

app.Run();

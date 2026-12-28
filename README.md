# AI Conversation Lab

A .NET 10 web application that lets multiple AI agents discuss a user-defined topic. 
The first agent initiates the discussion; agents then take turns and receive the full preceding transcript as context. 
Each completed response is persisted immediately.

## Requirements
- .NET 10 SDK
- API key for at least one configured provider

## Configure API keys
Set environment variables before running (PowerShell):

```powershell
$env:Providers__OpenAI__ApiKey = "your-openai-api-key"
$env:Providers__Anthropic__ApiKey = "your-anthropic-api-key"
```

Never commit API keys. Model IDs are provider-specific and should be set to models available to your account.

## Run

```powershell
cd src/AIConversationLab.Web
dotnet restore
dotnet run
```

Open the URL printed by ASP.NET Core. The dashboard lets you select the initial topic and exact opening prompt before starting.

## Storage
Each discussion gets one folder under `conversations/<year>/conversation-<id>/`:
- `conversation.json`: canonical structured session, including configuration, messages, timestamps and usage metadata.
- `conversation.md`: readable transcript, rewritten after every completed turn.

The `Storage:RootPath` setting controls the storage directory. 
The default in appsettings points to the repository's `conversations` folder when launched from the project directory.

## Initial providers
- `openai`: OpenAI Chat Completions API
- `anthropic`: Anthropic Messages API

To add another provider, implement `IAgentProvider` and register it in `AgentProviderFactory` and dependency injection. 
OpenAI-compatible endpoints can use the `openai` adapter if they implement the Chat Completions request/response contract; configurable base URL support is included in settings.

## Current starter limitations
This is an initial scaffold, not production-hardened software. Before public deployment, add authentication, per-session authorization, request validation, provider-specific rate-limit/retry handling, cost estimation, robust pause/cancel behavior, concurrency limits, log redaction, and automated tests. Full history is intentionally sent on every turn as requested; very long sessions can exceed provider context limits and increase API costs.

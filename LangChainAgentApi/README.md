# LangChain Agent API — Task #1

Part of [BizFirstAi/LangchainPoc](https://github.com/BizFirstAi/LangchainPoc).

A lightweight C# ASP.NET Web API that wraps a **LangChain.NET** AI agent.  
Send text in → get an AI response back. Simple as that.

---

## Project Structure

```
LangChainAgentApi/
├── Controllers/
│   └── AgentController.cs      ← POST /api/agent/chat  |  GET /api/agent/health
├── Models/
│   └── AgentModels.cs          ← AgentRequest / AgentResponse DTOs
├── Services/
│   ├── IAgentService.cs        ← Interface (swap agents without touching the controller)
│   └── LangChainAgentService.cs← LangChain.NET implementation (tryAGI)
├── Program.cs                  ← DI wiring + Swagger setup
├── appsettings.json            ← Config (API key goes here or in env var)
└── LangChainAgentApi.csproj
```

---

## Quick Start

### 1. Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- An OpenAI API key (get one at [platform.openai.com](https://platform.openai.com))

### 2. Configure your API key

**Option A — appsettings.json** (easiest for local dev):
```json
"OpenAI": {
  "ApiKey": "sk-...",
  "ModelId": "gpt-4o-mini"
}
```

**Option B — Environment variable** (recommended for production):
```bash
# Linux / macOS
export OPENAI__APIKEY="sk-..."

# Windows PowerShell
$env:OPENAI__APIKEY = "sk-..."
```

### 3. Run

```bash
cd LangChainAgentApi
dotnet restore
dotnet run
```

The API starts on `https://localhost:5001` (or `http://localhost:5000`).  
Swagger UI opens at `/` — use it to test right in the browser.

---

## API Reference

### POST `/api/agent/chat`

Send a text prompt; get an AI response.

**Request body:**
```json
{
  "text": "What is the capital of France?",
  "systemPrompt": "You are a geography expert."   // optional
}
```

**Success response (200):**
```json
{
  "success": true,
  "inputText": "What is the capital of France?",
  "response": "The capital of France is Paris.",
  "error": null,
  "timestamp": "2026-07-08T10:00:00Z"
}
```

**Error response (500):**
```json
{
  "success": false,
  "inputText": "...",
  "response": "",
  "error": "OpenAI:ApiKey is not configured.",
  "timestamp": "2026-07-08T10:00:00Z"
}
```

### GET `/api/agent/health`

Quick health check — confirms the service is up.

```json
{ "status": "healthy", "utc": "2026-07-08T10:00:00Z" }
```

---

## Adding More Agents (Future Tasks)

The architecture is designed for this. To add a new agent (e.g. SemanticKernel, Ollama, custom):

1. Create `Services/MyNewAgentService.cs` implementing `IAgentService`.
2. In `Program.cs`, change one line:
   ```csharp
   // Before
   builder.Services.AddScoped<IAgentService, LangChainAgentService>();
   // After
   builder.Services.AddScoped<IAgentService, MyNewAgentService>();
   ```
3. Done. Controller stays the same.

---

## NuGet Packages Used

| Package | Purpose |
|---|---|
| `LangChain` (0.17.1) | LangChain.NET — C# port of LangChain (tryAGI) |
| `LangChain.Providers.OpenAI` (0.17.0) | OpenAI provider for LangChain.NET |
| `Swashbuckle.AspNetCore` | Swagger / OpenAPI UI |

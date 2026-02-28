# Productivity Agent — Microsoft Agent Framework + MCP

A personal productivity assistant built in C# .NET 8. It uses the **Microsoft Agent Framework** (`Microsoft.Agents.AI`) as the AI backbone and a **custom MCP server** to expose Notes & Tasks tools over stdio.

## Architecture

```
AgentClient (Microsoft Agent Framework)
    │
    │  AIAgent.RunStreamingAsync()
    │  — auto-invokes tools via function calling
    │
    ├── OpenAI / Azure OpenAI (LLM backend)
    │
    └── MCP Tools (from McpServer subprocess)
            │ stdio pipe
            ▼
        McpServer (.NET 8 console app)
            ├── NoteTools  → add_note, get_notes, search_notes
            └── TaskTools  → add_task, complete_task, get_tasks, get_current_time
```

## Projects

| Project | Role |
|---|---|
| `McpServer` | Custom MCP server exposing Notes & Tasks tools over stdio |
| `AgentClient` | AI agent app — connects to the MCP server, runs an interactive chat loop |

## Prerequisites

- .NET 8 SDK
- OpenAI API key (or Azure OpenAI)

## Setup

```bash
# 1. Clone the repo
git clone <repo-url>
cd dotnet-productivity-agent-mcp/ProductivityAgentSolution

# 2. Set your API key
cp .env.example .env   # then fill in your key
# or just:
export OPENAI_API_KEY="sk-..."

# 3. Build
dotnet build ProductivityAgentSolution.sln

# 4. Run
cd AgentClient
dotnet run
```

Create a `.env` file in `ProductivityAgentSolution/`:
```
OPENAI_API_KEY=sk-...
```

Load it before running:
```bash
export $(cat .env | xargs)
```

## Tools Available

| Tool | Description |
|---|---|
| `add_note` | Save a note with a title and content |
| `get_notes` | Retrieve all saved notes |
| `search_notes` | Search notes by keyword |
| `add_task` | Add a task with priority (low / medium / high) |
| `complete_task` | Mark a task done by its ID |
| `get_tasks` | List tasks — filter by: all, pending, completed, high, medium, low |
| `get_current_time` | Get the current date and time |

## Example Session

```
You: Add three tasks: fix login bug (high), write unit tests (medium), update readme (low)
Assistant: Added 3 tasks:
  ⏳ [task_1] [HIGH] fix login bug
  ⏳ [task_2] [MEDIUM] write unit tests
  ⏳ [task_3] [LOW] update readme

You: Save a note — login bug is in AuthController.cs at line 47
Assistant: Note saved! [note_1] "Login Bug Location"

You: Complete task_1
Assistant: ✅ Task 'task_1' marked complete: 'fix login bug'

You: What time is it?
Assistant: Current time: Friday, February 28 2026 14:32:10
```

## Key Packages

- [`Microsoft.Agents.AI`](https://www.nuget.org/packages/Microsoft.Agents.AI) — Microsoft Agent Framework
- [`Microsoft.Agents.AI.OpenAI`](https://www.nuget.org/packages/Microsoft.Agents.AI.OpenAI) — OpenAI provider
- [`ModelContextProtocol`](https://www.nuget.org/packages/ModelContextProtocol) — MCP C# SDK
- [`OpenAI`](https://www.nuget.org/packages/OpenAI) — Base OpenAI client

## Azure OpenAI

Swap the client in `AgentClient/Program.cs` — the agent API is identical:

```csharp
using Azure.AI.OpenAI;
using Azure.Identity;

AIAgent agent = new AzureOpenAIClient(
        new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")!),
        new AzureCliCredential())
    .GetChatClient("gpt-4o-mini")
    .AsIChatClient()
    .AsAIAgent(name: "ProductivityAssistant", instructions: "...", tools: [.. mcpTools]);
```

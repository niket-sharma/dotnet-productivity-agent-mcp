# Build: Productivity Agent — Microsoft Agent Framework + Custom MCP Server (C# .NET)

## What You're Building

A **Personal Productivity Agent** console app in C# .NET 8 using the brand-new **Microsoft Agent Framework** (`Microsoft.Agents.AI`).

The solution has two projects:

| Project | Role |
|---|---|
| `McpServer` | Custom MCP server that exposes Notes & Tasks tools over stdio |
| `AgentClient` | The AI agent app — uses Microsoft Agent Framework, connects to the MCP server, runs an interactive chat loop |

**Key packages used:**
- `Microsoft.Agents.AI` — the new Microsoft Agent Framework (direct successor to Semantic Kernel + AutoGen)
- `Microsoft.Agents.AI.OpenAI` — OpenAI provider for Agent Framework
- `ModelContextProtocol` — MCP C# SDK (official)
- `OpenAI` — base OpenAI client

> ⚠️ Microsoft Agent Framework is in **public preview**. Use `--prerelease` when adding packages.

---

## Project Structure to Create

```
ProductivityAgentSolution/
├── ProductivityAgentSolution.sln
├── McpServer/
│   ├── McpServer.csproj
│   ├── Program.cs
│   ├── Storage/
│   │   └── InMemoryStore.cs
│   └── Tools/
│       ├── NoteTools.cs
│       └── TaskTools.cs
└── AgentClient/
    ├── AgentClient.csproj
    ├── Program.cs
    └── McpToolLoader.cs
```

---

## Step 1 — Scaffold the Solution

```bash
mkdir ProductivityAgentSolution && cd ProductivityAgentSolution
dotnet new sln -n ProductivityAgentSolution
dotnet new console -n McpServer -f net8.0
dotnet new console -n AgentClient -f net8.0
dotnet sln add McpServer/McpServer.csproj
dotnet sln add AgentClient/AgentClient.csproj
```

---

## Step 2 — McpServer Project

### `McpServer/McpServer.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AssemblyName>McpServer</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="ModelContextProtocol" Version="0.8.0-preview.1" />
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
  </ItemGroup>
</Project>
```

Install packages:
```bash
cd McpServer
dotnet add package ModelContextProtocol --prerelease
dotnet add package Microsoft.Extensions.Hosting
cd ..
```

---

### `McpServer/Storage/InMemoryStore.cs`

```csharp
namespace McpServer.Storage;

public record Note(string Id, string Title, string Content, DateTime CreatedAt);

public record TaskItem(
    string Id,
    string Description,
    string Priority,
    bool IsCompleted,
    DateTime CreatedAt);

public static class InMemoryStore
{
    public static List<Note> Notes { get; } = [];
    public static List<TaskItem> Tasks { get; } = [];

    private static int _noteCounter = 0;
    private static int _taskCounter = 0;

    public static string NextNoteId() => $"note_{++_noteCounter}";
    public static string NextTaskId() => $"task_{++_taskCounter}";
}
```

---

### `McpServer/Tools/NoteTools.cs`

```csharp
using System.ComponentModel;
using McpServer.Storage;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class NoteTools
{
    [McpServerTool, Description("Saves a new note with a title and content body")]
    public static string AddNote(
        [Description("Title of the note")] string title,
        [Description("Body/content of the note")] string content)
    {
        var note = new Note(
            Id: InMemoryStore.NextNoteId(),
            Title: title,
            Content: content,
            CreatedAt: DateTime.UtcNow);

        InMemoryStore.Notes.Add(note);
        return $"Note saved! ID: {note.Id}, Title: '{title}'";
    }

    [McpServerTool, Description("Retrieves all saved notes")]
    public static string GetNotes()
    {
        if (InMemoryStore.Notes.Count == 0)
            return "No notes found.";

        var lines = InMemoryStore.Notes.Select(n =>
            $"[{n.Id}] {n.Title}\n  Created: {n.CreatedAt:g}\n  Content: {n.Content}");

        return $"Found {InMemoryStore.Notes.Count} note(s):\n\n" + string.Join("\n\n", lines);
    }

    [McpServerTool, Description("Searches notes by keyword in title or content")]
    public static string SearchNotes(
        [Description("Keyword to search for")] string keyword)
    {
        var matches = InMemoryStore.Notes
            .Where(n => n.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                     || n.Content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
            return $"No notes matching '{keyword}'.";

        return string.Join("\n", matches.Select(n => $"[{n.Id}] {n.Title}: {n.Content}"));
    }
}
```

---

### `McpServer/Tools/TaskTools.cs`

```csharp
using System.ComponentModel;
using McpServer.Storage;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public static class TaskTools
{
    [McpServerTool, Description("Adds a new task to the task list")]
    public static string AddTask(
        [Description("Description of the task")] string description,
        [Description("Priority level: low, medium, or high")] string priority = "medium")
    {
        var validPriorities = new[] { "low", "medium", "high" };
        if (!validPriorities.Contains(priority.ToLower()))
            priority = "medium";

        var task = new TaskItem(
            Id: InMemoryStore.NextTaskId(),
            Description: description,
            Priority: priority.ToLower(),
            IsCompleted: false,
            CreatedAt: DateTime.UtcNow);

        InMemoryStore.Tasks.Add(task);
        return $"Task added! ID: {task.Id} | Priority: {priority.ToUpper()} | '{description}'";
    }

    [McpServerTool, Description("Marks a task as completed by its ID (e.g. task_1)")]
    public static string CompleteTask(
        [Description("The task ID to complete, e.g. 'task_1'")] string taskId)
    {
        var task = InMemoryStore.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
            return $"Task '{taskId}' not found.";

        var idx = InMemoryStore.Tasks.IndexOf(task);
        InMemoryStore.Tasks[idx] = task with { IsCompleted = true };
        return $"✅ Task '{taskId}' marked complete: '{task.Description}'";
    }

    [McpServerTool, Description("Gets tasks filtered by status or priority. Filter options: all, pending, completed, high, medium, low")]
    public static string GetTasks(
        [Description("Filter: all, pending, completed, high, medium, low")] string filter = "all")
    {
        var filtered = filter.ToLower() switch
        {
            "pending"   => InMemoryStore.Tasks.Where(t => !t.IsCompleted),
            "completed" => InMemoryStore.Tasks.Where(t => t.IsCompleted),
            "high"      => InMemoryStore.Tasks.Where(t => t.Priority == "high"),
            "medium"    => InMemoryStore.Tasks.Where(t => t.Priority == "medium"),
            "low"       => InMemoryStore.Tasks.Where(t => t.Priority == "low"),
            _           => InMemoryStore.Tasks.AsEnumerable()
        };

        var list = filtered.ToList();
        if (list.Count == 0)
            return $"No tasks for filter '{filter}'.";

        var lines = list.Select(t =>
        {
            var icon = t.IsCompleted ? "✅" : "⏳";
            return $"{icon} [{t.Id}] [{t.Priority.ToUpper()}] {t.Description}";
        });

        return $"Tasks ({filter}):\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Returns the current local date and time")]
    public static string GetCurrentTime() =>
        $"Current time: {DateTime.Now:dddd, MMMM dd yyyy HH:mm:ss}";
}
```

---

### `McpServer/Program.cs`

```csharp
using McpServer.Tools;
using ModelContextProtocol.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// IMPORTANT: Silence all logging — any console output corrupts the stdio MCP protocol
var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.None);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<NoteTools>()
    .WithTools<TaskTools>();

await builder.Build().RunAsync();
```

---

## Step 3 — AgentClient Project

### `AgentClient/AgentClient.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- Microsoft Agent Framework — the new framework (successor to SK + AutoGen) -->
    <PackageReference Include="Microsoft.Agents.AI" Version="1.0.0-preview.260205.1" />
    <PackageReference Include="Microsoft.Agents.AI.OpenAI" Version="1.0.0-preview.260205.1" />
    <!-- MCP C# SDK for connecting to our custom MCP server -->
    <PackageReference Include="ModelContextProtocol" Version="0.8.0-preview.1" />
    <!-- Base OpenAI client -->
    <PackageReference Include="OpenAI" Version="2.8.0" />
  </ItemGroup>
</Project>
```

Install packages:
```bash
cd AgentClient
dotnet add package Microsoft.Agents.AI --prerelease
dotnet add package Microsoft.Agents.AI.OpenAI --prerelease
dotnet add package ModelContextProtocol --prerelease
dotnet add package OpenAI
cd ..
```

---

### `AgentClient/McpToolLoader.cs`

```csharp
using Microsoft.Agents.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol.Transport;

namespace AgentClient;

public static class McpToolLoader
{
    private static IMcpClient? _client;

    /// <summary>
    /// Launches the custom MCP server as a subprocess (stdio), discovers all its tools,
    /// and returns them as AITool instances ready to be passed to the Agent Framework AIAgent.
    /// </summary>
    public static async Task<IList<AITool>> LoadToolsAsync()
    {
        // Launch McpServer as a child process — communicates over stdin/stdout
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "productivity-mcp",
            Command = "dotnet",
            Arguments = ["run", "--project", "../McpServer/McpServer.csproj", "--no-launch-profile"]
        });

        _client = await McpClientFactory.CreateAsync(transport);

        // Discover all tools exposed by the MCP server
        var mcpTools = await _client.ListToolsAsync();

        // Convert to AITool (the Agent Framework tool abstraction)
        return mcpTools.Cast<AITool>().ToList();
    }
}
```

---

### `AgentClient/Program.cs`

```csharp
using AgentClient;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

Console.WriteLine("🚀 Starting Productivity Agent (Microsoft Agent Framework)...\n");

// ── 1. Get tools from our custom MCP server ────────────────────────────────
Console.WriteLine("⏳ Loading tools from custom MCP server...");
var mcpTools = await McpToolLoader.LoadToolsAsync();
Console.WriteLine($"✅ Loaded {mcpTools.Count} MCP tools: {string.Join(", ", mcpTools.Select(t => t.Name))}\n");

// ── 2. Create the LLM client via Microsoft Agent Framework ─────────────────
// Option A: OpenAI
string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Set OPENAI_API_KEY environment variable");

AIAgent agent = new OpenAIClient(apiKey)
    .GetChatClient("gpt-4o-mini")
    .AsIChatClient()               // Microsoft.Extensions.AI bridge
    .AsAIAgent(
        name: "ProductivityAssistant",
        instructions: """
            You are a smart productivity assistant that helps users manage notes and tasks.
            
            You have access to these tools:
            - add_note: save a note with title and content
            - get_notes: retrieve all notes
            - search_notes: search notes by keyword
            - add_task: create a task with a priority level (low/medium/high)
            - complete_task: mark a task done by its ID
            - get_tasks: list tasks, optionally filtered
            - get_current_time: get the current date and time

            Always use tools to actually perform actions — never simulate or pretend.
            When the user asks to add multiple items, call the tool once per item.
            After performing an action, give a short confirmation of what was done.
            Keep responses concise and action-oriented.
            """,
        tools: [.. mcpTools]
    );

// Option B: Azure OpenAI (comment out Option A and uncomment this)
// using Azure.AI.OpenAI;
// using Azure.Identity;
// AIAgent agent = new AzureOpenAIClient(
//         new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")!),
//         new AzureCliCredential())
//     .GetChatClient(Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT") ?? "gpt-4o-mini")
//     .AsAIAgent(
//         name: "ProductivityAssistant",
//         instructions: "...",
//         tools: [.. mcpTools]
//     );

// ── 3. Interactive agentic chat loop ───────────────────────────────────────
Console.WriteLine("💬 Productivity Agent ready! Type 'exit' to quit.");
Console.WriteLine("Try: 'Add a high priority task to fix the login bug'");
Console.WriteLine("Try: 'Save a note about the architecture decisions we made today'");
Console.WriteLine(new string('─', 65) + "\n");

var history = new List<ChatMessage>();

while (true)
{
    Console.Write("You: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Goodbye!");
        break;
    }

    history.Add(new ChatMessage(ChatRole.User, input));

    Console.Write("\nAssistant: ");

    // Streaming response from the agent (auto-invokes MCP tools as needed)
    var sb = new System.Text.StringBuilder();
    await foreach (var chunk in agent.RunStreamingAsync(history))
    {
        Console.Write(chunk);
        sb.Append(chunk);
    }

    Console.WriteLine("\n" + new string('─', 65) + "\n");
    history.Add(new ChatMessage(ChatRole.Assistant, sb.ToString()));
}
```

---

## Step 4 — Environment Setup & Run

```bash
# Set your OpenAI API key
export OPENAI_API_KEY="sk-..."          # Linux/Mac
# setx OPENAI_API_KEY "sk-..."          # Windows

# Build both projects
dotnet build ProductivityAgentSolution.sln

# Run the agent client (it auto-launches the MCP server subprocess)
cd AgentClient
dotnet run
```

---

## Example Session

```
You: Add three tasks: fix login bug (high), write unit tests (medium), update readme (low)
Assistant: Done! Added 3 tasks:
  ⏳ [task_1] [HIGH] fix login bug
  ⏳ [task_2] [MEDIUM] write unit tests
  ⏳ [task_3] [LOW] update readme

You: Save a note about the login bug — it's in AuthController.cs at line 47
Assistant: Note saved! [note_1] "Login Bug Location" — Issue in AuthController.cs at line 47.

You: Show all high priority tasks
Assistant: Tasks (high):
  ⏳ [task_1] [HIGH] fix login bug

You: Complete task_1
Assistant: ✅ Task 'task_1' marked complete: 'fix login bug'

You: What time is it?
Assistant: Current time: Thursday, February 26 2026 14:32:10
```

---

## Architecture Summary

```
AgentClient (Microsoft Agent Framework)
    │
    │  AIAgent.RunStreamingAsync()
    │  — auto-invokes tools via function calling
    │
    ├── OpenAI / Azure OpenAI (LLM backend)
    │
    └── MCP Tools (from custom McpServer subprocess)
            │ stdio pipe (stdin/stdout)
            ▼
        McpServer (.NET 8 console app)
            ├── NoteTools  → add_note, get_notes, search_notes
            └── TaskTools  → add_task, complete_task, get_tasks, get_current_time
```

**Key Microsoft Agent Framework APIs used:**

| API | What it does |
|---|---|
| `.AsIChatClient()` | Bridges OpenAI client to `Microsoft.Extensions.AI` |
| `.AsAIAgent(name, instructions, tools)` | Creates an `AIAgent` from any `IChatClient` |
| `agent.RunStreamingAsync(history)` | Runs the agent with auto tool-calling, streams output |
| `AITool` | Base tool abstraction — MCP tools implement this |
| `McpClientFactory.CreateAsync()` | Connects to MCP server via transport |
| `StdioClientTransport` | Launches MCP server as subprocess over stdio |

---

## Notes & Troubleshooting

- **Package versions**: MAF is in preview — check https://www.nuget.org/packages/Microsoft.Agents.AI for latest version
- **Stdio corruption**: The MCP server MUST silence all logging (`ClearProviders()`), otherwise stdout gets corrupted
- **Build from source**: If NuGet packages are behind, clone https://github.com/microsoft/agent-framework and reference directly
- **Azure OpenAI**: Swap `OpenAIClient` for `AzureOpenAIClient` — no other changes needed (agent API is identical)
- **Add more tools**: Just add a new `[McpServerToolType]` class in `McpServer/Tools/` and register it with `.WithTools<YourClass>()` in Program.cs — the agent discovers them automatically
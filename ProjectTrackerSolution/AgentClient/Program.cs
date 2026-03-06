using AgentClient;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

Console.WriteLine("=== Project Tracker Agent (Microsoft Agent Framework) ===\n");

// ── 1. Load tools from McpServer subprocess ────────────────────────────────
Console.WriteLine("Loading tools from MCP server...");
var mcpTools = await McpToolLoader.LoadToolsAsync();
Console.WriteLine($"Loaded {mcpTools.Count} MCP tools: {string.Join(", ", mcpTools.Select(t => t.Name))}\n");

// ── 2. Build the OpenAI-backed ChatClientAgent ─────────────────────────────
string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Set OPENAI_API_KEY environment variable");

IChatClient chatClient = new OpenAIClient(apiKey)
    .GetChatClient("gpt-4o-mini")
    .AsIChatClient();

ChatClientAgent agent = new(
    chatClient,
    instructions: """
        You are a project and task tracking assistant for a software company.
        You help teams manage projects and their associated tasks via a legacy .NET 4.8 REST API.

        You have access to these tools:
        - GetProjects: list all projects
        - CreateProject: create a new project (name required, description optional)
        - GetTasks: list tasks — filter by projectId (0 = all projects) and/or priority
        - CreateTask: create a task (projectId + title required; priority, description, assignedTo optional)
        - UpdateTaskStatus: change a task's status

        Priority values: Low, Medium, High, Critical
        Task status values: Todo, InProgress, Done

        Always use tools to perform actions — never simulate results.
        When creating tasks, confirm the projectId first if not provided.
        After any action, give a brief, structured summary of what was done.
        """,
    name: "ProjectTrackerAssistant",
    description: null,
    tools: mcpTools,
    loggerFactory: null,
    services: null);

// Session tracks conversation history automatically across turns
var session = await agent.CreateSessionAsync();

// ── 3. Interactive chat loop ───────────────────────────────────────────────
Console.WriteLine("Agent ready! Type 'exit' to quit.");
Console.WriteLine("Try: 'Create a project called Website Redesign'");
Console.WriteLine("Try: 'Add a high priority task to project 1: implement login page, assigned to Alice'");
Console.WriteLine("Try: 'Show all critical tasks'");
Console.WriteLine(new string('-', 65) + "\n");

while (true)
{
    Console.Write("You: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Goodbye!");
        break;
    }

    Console.Write("\nAssistant: ");

    await foreach (var update in agent.RunStreamingAsync(input, session, null, default))
    {
        if (!string.IsNullOrEmpty(update.Text))
            Console.Write(update.Text);
    }

    Console.WriteLine("\n" + new string('-', 65) + "\n");
}

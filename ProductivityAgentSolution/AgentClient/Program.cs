using AgentClient;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

Console.WriteLine("Starting Productivity Agent (Microsoft Agent Framework)...\n");

// ── 1. Get tools from our custom MCP server ────────────────────────────────
Console.WriteLine("Loading tools from custom MCP server...");
var mcpTools = await McpToolLoader.LoadToolsAsync();
Console.WriteLine($"Loaded {mcpTools.Count} MCP tools: {string.Join(", ", mcpTools.Select(t => t.Name))}\n");

// ── 2. Create the LLM client and wrap as AIAgent ───────────────────────────
string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Set OPENAI_API_KEY environment variable");

IChatClient chatClient = new OpenAIClient(apiKey)
    .GetChatClient("gpt-4o-mini")
    .AsIChatClient();

// ChatClientAgent: wraps IChatClient with instructions + MCP tools
ChatClientAgent agent = new(
    chatClient,
    instructions: """
        You are a smart productivity assistant that helps users manage notes and tasks.

        You have access to these tools:
        - AddNote: save a note with title and content
        - GetNotes: retrieve all notes
        - SearchNotes: search notes by keyword
        - AddTask: create a task with a priority level (low/medium/high)
        - CompleteTask: mark a task done by its ID
        - GetTasks: list tasks, optionally filtered
        - GetCurrentTime: get the current date and time

        Always use tools to actually perform actions — never simulate or pretend.
        When the user asks to add multiple items, call the tool once per item.
        After performing an action, give a short confirmation of what was done.
        Keep responses concise and action-oriented.
        """,
    name: "ProductivityAssistant",
    description: null,
    tools: mcpTools,
    loggerFactory: null,
    services: null);

// Session tracks conversation history across turns automatically
var session = await agent.CreateSessionAsync();

// ── 3. Interactive agentic chat loop ───────────────────────────────────────
Console.WriteLine("Productivity Agent ready! Type 'exit' to quit.");
Console.WriteLine("Try: 'Add a high priority task to fix the login bug'");
Console.WriteLine("Try: 'Save a note about the architecture decisions we made today'");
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

    // Streaming response — agent auto-invokes MCP tools as needed
    await foreach (var update in agent.RunStreamingAsync(input, session, null, default))
    {
        if (!string.IsNullOrEmpty(update.Text))
            Console.Write(update.Text);
    }

    Console.WriteLine("\n" + new string('-', 65) + "\n");
}

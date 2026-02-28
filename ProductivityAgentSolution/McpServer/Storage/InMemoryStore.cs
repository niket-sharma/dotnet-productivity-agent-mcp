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

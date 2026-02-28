using System.ComponentModel;
using McpServer.Storage;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public class TaskTools
{
    [McpServerTool, Description("Adds a new task to the task list")]
    public string AddTask(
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
    public string CompleteTask(
        [Description("The task ID to complete, e.g. 'task_1'")] string taskId)
    {
        var task = InMemoryStore.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
            return $"Task '{taskId}' not found.";

        var idx = InMemoryStore.Tasks.IndexOf(task);
        InMemoryStore.Tasks[idx] = task with { IsCompleted = true };
        return $"Task '{taskId}' marked complete: '{task.Description}'";
    }

    [McpServerTool, Description("Gets tasks filtered by status or priority. Filter options: all, pending, completed, high, medium, low")]
    public string GetTasks(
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
            var icon = t.IsCompleted ? "[done]" : "[pending]";
            return $"{icon} [{t.Id}] [{t.Priority.ToUpper()}] {t.Description}";
        });

        return $"Tasks ({filter}):\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Returns the current local date and time")]
    public string GetCurrentTime() =>
        $"Current time: {DateTime.Now:dddd, MMMM dd yyyy HH:mm:ss}";
}

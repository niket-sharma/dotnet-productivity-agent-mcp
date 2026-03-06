using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public class TaskTools
{
    private readonly ApiClient _api;

    public TaskTools(ApiClient api) => _api = api;

    [McpServerTool, Description(
        "Gets tasks. Pass projectId > 0 to filter by project, or 0 for all projects. " +
        "Optionally filter by priority: Low, Medium, High, Critical.")]
    public async Task<string> GetTasks(
        [Description("Project ID to filter by; use 0 to get tasks across all projects")] int projectId = 0,
        [Description("Priority filter: Low, Medium, High, Critical, or empty for all")] string priority = "")
    {
        string url;
        if (projectId > 0)
            url = $"/api/projects/{projectId}/tasks";
        else
            url = string.IsNullOrWhiteSpace(priority)
                ? "/api/tasks"
                : $"/api/tasks?priority={Uri.EscapeDataString(priority)}";

        var response = await _api.Http.GetAsync(url);
        if (!response.IsSuccessStatusCode)
            return $"Error fetching tasks: {response.StatusCode}";

        var json = await response.Content.ReadAsStringAsync();
        var tasks = JsonSerializer.Deserialize<JsonArray>(json);

        if (tasks == null || tasks.Count == 0)
            return "No tasks found.";

        // Client-side priority filter when using the project endpoint
        IEnumerable<JsonNode?> filtered = tasks;
        if (projectId > 0 && !string.IsNullOrWhiteSpace(priority))
            filtered = tasks.Where(t =>
                string.Equals(t!["priority"]?.ToString(), priority,
                    StringComparison.OrdinalIgnoreCase));

        var list = filtered.ToList();
        if (list.Count == 0)
            return $"No tasks found for projectId={projectId}, priority={priority}.";

        var lines = list.Select(t =>
        {
            var assigned = t!["assignedTo"]?.ToString();
            var suffix = string.IsNullOrEmpty(assigned) ? "" : $" (assigned: {assigned})";
            return $"[{t["id"]}] [{t["priority"]}] [{t["status"]}] {t["title"]}{suffix}";
        });

        return $"Tasks ({list.Count}):\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Creates a new task inside a project")]
    public async Task<string> CreateTask(
        [Description("ID of the project this task belongs to")] int projectId,
        [Description("Title of the task")] string title,
        [Description("Priority: Low, Medium, High, or Critical")] string priority = "Medium",
        [Description("Optional detailed description")] string description = "",
        [Description("Optional name of the person assigned to the task")] string assignedTo = "")
    {
        var payload = new { projectId, title, description, priority, assignedTo };
        var body = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        var response = await _api.Http.PostAsync("/api/tasks", body);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            return $"Error creating task: {response.StatusCode} — {json}";

        var task = JsonSerializer.Deserialize<JsonNode>(json);
        return $"Task created! ID: {task!["id"]}, " +
               $"Title: '{task["title"]}', " +
               $"Priority: {task["priority"]}, " +
               $"Status: {task["status"]}, " +
               $"Project: {task["projectId"]}";
    }

    [McpServerTool, Description("Updates the status of a task. Valid statuses: Todo, InProgress, Done")]
    public async Task<string> UpdateTaskStatus(
        [Description("ID of the task to update")] int taskId,
        [Description("New status: Todo, InProgress, or Done")] string status)
    {
        var body = new StringContent(
            JsonSerializer.Serialize(new { status }),
            Encoding.UTF8,
            "application/json");

        var response = await _api.Http.PutAsync($"/api/tasks/{taskId}/status", body);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            return $"Error updating task {taskId}: {response.StatusCode} — {json}";

        var task = JsonSerializer.Deserialize<JsonNode>(json);
        return $"Task {taskId} updated! Title: '{task!["title"]}', Status: {task["status"]}";
    }
}

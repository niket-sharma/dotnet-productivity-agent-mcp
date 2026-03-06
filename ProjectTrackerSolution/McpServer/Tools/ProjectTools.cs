using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace McpServer.Tools;

[McpServerToolType]
public class ProjectTools
{
    private readonly ApiClient _api;

    public ProjectTools(ApiClient api) => _api = api;

    [McpServerTool, Description("Lists all projects in the system")]
    public async Task<string> GetProjects()
    {
        var response = await _api.Http.GetAsync("/api/projects");
        if (!response.IsSuccessStatusCode)
            return $"Error fetching projects: {response.StatusCode}";

        var json = await response.Content.ReadAsStringAsync();
        var projects = JsonSerializer.Deserialize<JsonArray>(json);

        if (projects == null || projects.Count == 0)
            return "No projects found.";

        var lines = projects.Select(p =>
            $"[{p!["id"]}] {p["name"]} | Status: {p["status"]} | {p["description"]}");

        return $"Found {projects.Count} project(s):\n\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Creates a new project with a name and optional description")]
    public async Task<string> CreateProject(
        [Description("Name of the project")] string name,
        [Description("Optional description of the project")] string description = "")
    {
        var body = new StringContent(
            JsonSerializer.Serialize(new { name, description }),
            Encoding.UTF8,
            "application/json");

        var response = await _api.Http.PostAsync("/api/projects", body);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            return $"Error creating project: {response.StatusCode} — {json}";

        var project = JsonSerializer.Deserialize<JsonNode>(json);
        return $"Project created! ID: {project!["id"]}, Name: '{project["name"]}', Status: {project["status"]}";
    }
}

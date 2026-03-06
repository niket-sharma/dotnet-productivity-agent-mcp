using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace AgentClient;

public static class McpToolLoader
{
    /// <summary>
    /// Launches McpServer as a stdio subprocess, discovers all MCP tools,
    /// and returns them as AITool instances for ChatClientAgent.
    /// </summary>
    public static async Task<IList<AITool>> LoadToolsAsync()
    {
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name      = "project-tracker-mcp",
            Command   = "dotnet",
            Arguments = ["run", "--project", "../McpServer/McpServer.csproj", "--no-launch-profile"]
        });

        var client = await McpClient.CreateAsync(transport);

        var mcpTools = await client.ListToolsAsync();
        return mcpTools.Cast<AITool>().ToList();
    }
}

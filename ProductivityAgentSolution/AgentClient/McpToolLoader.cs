using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace AgentClient;

public static class McpToolLoader
{
    /// <summary>
    /// Launches the custom MCP server as a subprocess (stdio), discovers all its tools,
    /// and returns them as AITool instances ready to be passed to ChatClientAgent.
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

        var client = await McpClient.CreateAsync(transport);

        // Discover all tools exposed by the MCP server (McpClientTool : AIFunction : AITool)
        var mcpTools = await client.ListToolsAsync();
        return mcpTools.Cast<AITool>().ToList();
    }
}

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

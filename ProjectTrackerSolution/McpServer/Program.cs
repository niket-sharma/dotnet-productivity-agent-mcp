using McpServer;
using McpServer.Tools;
using ModelContextProtocol.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// IMPORTANT: Silence all logging — any console output corrupts the stdio MCP protocol
var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(LogLevel.None);

// Singleton HttpClient wrapper — injected into tool classes via DI
builder.Services.AddSingleton<ApiClient>();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<ProjectTools>()
    .WithTools<TaskTools>();

await builder.Build().RunAsync();

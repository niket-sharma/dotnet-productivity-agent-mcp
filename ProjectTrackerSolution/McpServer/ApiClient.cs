using System.Net.Http.Headers;

namespace McpServer;

// Registered as singleton in DI — injected into ProjectTools and TaskTools
public class ApiClient
{
    public HttpClient Http { get; }

    public ApiClient()
    {
        Http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5050")
        };
        Http.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
    }
}

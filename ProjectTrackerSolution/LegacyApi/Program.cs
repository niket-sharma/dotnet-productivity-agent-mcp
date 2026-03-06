using System;
using Microsoft.Owin.Hosting;

namespace LegacyApi
{
    class Program
    {
        static void Main(string[] args)
        {
            const string baseUrl = "http://localhost:5050";

            using (WebApp.Start<Startup>(baseUrl))
            {
                Console.WriteLine("=== Legacy Project Tracker API (.NET 4.8) ===");
                Console.WriteLine($"Running on {baseUrl}");
                Console.WriteLine();
                Console.WriteLine("Endpoints:");
                Console.WriteLine("  GET    /api/projects");
                Console.WriteLine("  POST   /api/projects");
                Console.WriteLine("  GET    /api/projects/{id}/tasks");
                Console.WriteLine("  POST   /api/tasks");
                Console.WriteLine("  PUT    /api/tasks/{id}/status");
                Console.WriteLine("  GET    /api/tasks?priority=High");
                Console.WriteLine();
                Console.WriteLine("Press Enter to stop...");
                Console.ReadLine();
            }
        }
    }
}

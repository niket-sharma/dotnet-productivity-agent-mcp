using System;
using System.Linq;
using System.Web.Http;
using LegacyApi.Models;
using LegacyApi.Storage;
using Newtonsoft.Json.Linq;

namespace LegacyApi.Controllers
{
    public class TasksController : ApiController
    {
        // POST /api/tasks
        // Body: { "projectId": 1, "title": "...", "description": "...", "priority": "High", "assignedTo": "..." }
        [HttpPost]
        [Route("api/tasks")]
        public IHttpActionResult CreateTask([FromBody] TaskItem input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.Title))
                return BadRequest("Task title is required.");

            var project = InMemoryStore.Projects.FirstOrDefault(p => p.Id == input.ProjectId);
            if (project == null)
                return BadRequest($"Project {input.ProjectId} not found.");

            var task = new TaskItem
            {
                Id          = InMemoryStore.NextTaskId(),
                ProjectId   = input.ProjectId,
                Title       = input.Title,
                Description = input.Description ?? "",
                Priority    = input.Priority,
                Status      = TaskStatus.Todo,
                AssignedTo  = input.AssignedTo ?? "",
                CreatedAt   = DateTime.UtcNow
            };

            InMemoryStore.Tasks.Add(task);
            return Created(new Uri(Request.RequestUri, $"api/tasks/{task.Id}"), task);
        }

        // PUT /api/tasks/{id}/status
        // Body: { "status": "InProgress" }
        [HttpPut]
        [Route("api/tasks/{id}/status")]
        public IHttpActionResult UpdateTaskStatus(int id, [FromBody] JObject body)
        {
            var task = InMemoryStore.Tasks.FirstOrDefault(t => t.Id == id);
            if (task == null)
                return NotFound();

            string statusStr = body?["status"]?.ToString();
            TaskStatus newStatus;
            if (!Enum.TryParse(statusStr, ignoreCase: true, out newStatus))
                return BadRequest($"Invalid status '{statusStr}'. Valid values: Todo, InProgress, Done");

            task.Status = newStatus;
            return Ok(task);
        }

        // GET /api/tasks?priority=high
        [HttpGet]
        [Route("api/tasks")]
        public IHttpActionResult GetTasks([FromUri] string priority = null)
        {
            var query = InMemoryStore.Tasks.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(priority))
            {
                TaskPriority p;
                if (!Enum.TryParse(priority, ignoreCase: true, out p))
                    return BadRequest($"Invalid priority '{priority}'. Valid values: Low, Medium, High, Critical");
                query = query.Where(t => t.Priority == p);
            }

            return Ok(query.ToList());
        }
    }
}

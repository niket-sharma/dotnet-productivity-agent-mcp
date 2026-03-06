using System;
using System.Linq;
using System.Web.Http;
using LegacyApi.Models;
using LegacyApi.Storage;

namespace LegacyApi.Controllers
{
    public class ProjectsController : ApiController
    {
        // GET /api/projects
        [HttpGet]
        [Route("api/projects")]
        public IHttpActionResult GetProjects()
        {
            return Ok(InMemoryStore.Projects);
        }

        // POST /api/projects
        // Body: { "name": "...", "description": "..." }
        [HttpPost]
        [Route("api/projects")]
        public IHttpActionResult CreateProject([FromBody] Project input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.Name))
                return BadRequest("Project name is required.");

            var project = new Project
            {
                Id          = InMemoryStore.NextProjectId(),
                Name        = input.Name,
                Description = input.Description ?? "",
                Status      = ProjectStatus.Active,
                CreatedAt   = DateTime.UtcNow
            };

            InMemoryStore.Projects.Add(project);
            return Created(new Uri(Request.RequestUri, $"api/projects/{project.Id}"), project);
        }

        // GET /api/projects/{id}/tasks
        [HttpGet]
        [Route("api/projects/{id}/tasks")]
        public IHttpActionResult GetTasksForProject(int id)
        {
            var project = InMemoryStore.Projects.FirstOrDefault(p => p.Id == id);
            if (project == null)
                return NotFound();

            var tasks = InMemoryStore.Tasks
                .Where(t => t.ProjectId == id)
                .ToList();

            return Ok(tasks);
        }
    }
}

using System.Collections.Generic;
using System.Threading;
using LegacyApi.Models;

namespace LegacyApi.Storage
{
    public static class InMemoryStore
    {
        private static int _projectCounter = 0;
        private static int _taskCounter    = 0;

        public static readonly List<Project>  Projects = new List<Project>();
        public static readonly List<TaskItem> Tasks    = new List<TaskItem>();

        public static int NextProjectId() => Interlocked.Increment(ref _projectCounter);
        public static int NextTaskId()    => Interlocked.Increment(ref _taskCounter);
    }
}

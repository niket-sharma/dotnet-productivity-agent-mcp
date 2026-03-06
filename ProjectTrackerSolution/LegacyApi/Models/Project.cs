using System;

namespace LegacyApi.Models
{
    public enum ProjectStatus
    {
        Active,
        Completed,
        OnHold
    }

    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ProjectStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

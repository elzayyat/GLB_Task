using System;
using System.ComponentModel.DataAnnotations;

namespace GlobalTaskApp.Models
{
    public class TaskItem
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 100 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? DueDate { get; set; }
        
        [Required]
        public string Priority { get; set; } = "Medium"; // High, Medium, Low

        public string Category { get; set; } = "General"; // Work, Personal, Health, General

        [Range(0, 100)]
        public int Progress { get; set; } = 0;

        [StringLength(200)]
        public string? Tags { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Relation to the ApplicationUser
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }
    }
}

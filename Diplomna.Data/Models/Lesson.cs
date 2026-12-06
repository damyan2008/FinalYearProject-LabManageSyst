using System.ComponentModel.DataAnnotations;

using static Diplomna.Data.Common.DataConstants;

namespace Diplomna.Data.Models
{
    /// <summary>
    /// A public lesson where a user shares knowledge about lab equipment.
    /// </summary>
    public class Lesson
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(LessonTitleMaxLength)]
        public string Title { get; set; } = null!;

        [Required]
        [MaxLength(LessonContentMaxLength)]
        public string Content { get; set; } = null!;

        public bool IsPublic { get; set; } = true;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public DateTime? ModifiedOn { get; set; }

        public string AuthorId { get; set; } = null!;

        public ApplicationUser Author { get; set; } = null!;
    }
}

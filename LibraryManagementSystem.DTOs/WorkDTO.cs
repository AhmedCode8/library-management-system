using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the content types for a work. </summary>
    public enum WorkContentType
    {
        BookPrint,
        BookElec,
        Article
    }

    /// <summary> Represents intellectual work data. </summary>
    public class WorkDTO
    {
        public int WorkId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? ParentWorkId { get; set; }
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }
        public string? Description { get; set; }
        public string? SubjectClassification { get; set; }
        public string? DeweyDecimal { get; set; }
        public WorkContentType ContentType { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

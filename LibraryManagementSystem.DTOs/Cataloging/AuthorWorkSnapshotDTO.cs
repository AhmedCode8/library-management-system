namespace LibraryManagementSystem.DTOs
{
    /// <summary>
    /// Composite DTO representing an intellectual work linked to a specific author along with their contribution role
    /// (mapped from an inner join between dbo.work_authors and dbo.work).
    /// </summary>
    public class AuthorWorkSnapshotDTO
    {
        public int WorkId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? PublicationYear { get; set; }
        public WorkContentType ContentType { get; set; }
        public bool IsWorkActive { get; set; }
        public int AuthorId { get; set; }
        public string Role { get; set; } = string.Empty;
    }
}

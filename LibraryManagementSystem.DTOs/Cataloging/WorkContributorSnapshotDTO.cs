namespace LibraryManagementSystem.DTOs
{
    /// <summary>
    /// Composite DTO representing an author's contribution to an intellectual work
    /// (mapped from an inner join between dbo.work_authors and dbo.authors).
    /// </summary>
    public class WorkContributorSnapshotDTO
    {
        public int WorkId { get; set; }
        public int AuthorId { get; set; }
        public string AuthorFullName { get; set; } = string.Empty;
        public string? Nationality { get; set; }
        public bool IsAuthorActive { get; set; }
        public string Role { get; set; } = string.Empty;
    }
}

namespace LibraryManagementSystem.DTOs
{
    public class ArticleDetailsSnapshotDTO
    {
        // Article fields (dbo.article)
        public int ArticleId { get; set; }
        public int WorkId { get; set; }
        public int JournalId { get; set; }
        public int? Volume { get; set; }
        public int? Issue { get; set; }
        public string? PagesRange { get; set; }

        // Parent Work fields (dbo.work)
        public string Title { get; set; } = string.Empty;
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }
        public string? SubjectClassification { get; set; }
        public string? DeweyDecimal { get; set; }
        public bool IsWorkActive { get; set; }

        // Academic Journal fields (dbo.journals)
        public string JournalName { get; set; } = string.Empty;
        public string? Issn { get; set; }
    }
}

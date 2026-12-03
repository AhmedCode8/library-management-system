namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents journal article data. </summary>
    public class ArticleDTO
    {
        public int ArticleId { get; set; }
        public int WorkId { get; set; }
        public int JournalId { get; set; }
        public int? Volume { get; set; }
        public int? Issue { get; set; }
        public string? PagesRange { get; set; }
    }
}

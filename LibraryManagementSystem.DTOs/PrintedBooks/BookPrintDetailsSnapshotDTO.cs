namespace LibraryManagementSystem.DTOs.PrintedBooks
{
    /// <summary>
    /// Composite DTO combining a print edition with its parent intellectual work metadata
    /// and associated publisher details (mapped from book_print INNER JOIN work LEFT JOIN Publishers).
    /// </summary>
    public class BookPrintDetailsSnapshotDTO
    {
        // 1. Print edition fields (dbo.book_print)
        public int BookPrintId { get; set; }
        public int WorkId { get; set; }
        public string? EditionName { get; set; }
        public string? Isbn { get; set; }
        public int? PageCount { get; set; }
        public int? PublisherId { get; set; }
        public string? CoverType { get; set; }

        // 2. Parent intellectual work fields (dbo.work — INNER JOIN)
        public string Title { get; set; } = string.Empty;
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }
        public string? SubjectClassification { get; set; }
        public string? DeweyDecimal { get; set; }
        public bool IsWorkActive { get; set; }

        // 3. Publisher fields (dbo.Publishers — LEFT JOIN because publisher_id is NULLable in DDL)
        public string? PublisherName { get; set; }
        public string? PublisherCountry { get; set; }
        public bool? IsPublisherActive { get; set; }
    }
}

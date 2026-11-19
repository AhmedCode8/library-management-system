namespace LibraryManagementSystem.DTOs.ElectronicBooks
{
    /// <summary>
    /// Composite DTO combining an electronic book manifestation with its parent intellectual work metadata
    /// (mapped from an inner join between dbo.book_elec and dbo.work).
    /// </summary>
    public class BookElecDetailsSnapshotDTO
    {
        // 1. Electronic book manifestation fields (dbo.book_elec)
        public int ElecId { get; set; }
        public int WorkId { get; set; }
        public string? Isbn { get; set; }
        public string? FileFormat { get; set; }
        public double? FileSizeMb { get; set; }
        public string? AccessUrl { get; set; }
        public bool DrmProtection { get; set; }

        // 2. Parent intellectual work fields joined from dbo.work
        public string Title { get; set; } = string.Empty;
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }
        public string? SubjectClassification { get; set; }
        public string? DeweyDecimal { get; set; }
        public bool IsWorkActive { get; set; }
    }
}

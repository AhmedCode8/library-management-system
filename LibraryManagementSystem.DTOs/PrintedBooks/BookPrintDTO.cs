namespace LibraryManagementSystem.DTOs.PrintedBooks
{
    /// <summary> Represents physical print edition data of a work. </summary>
    public class BookPrintDTO
    {
        public int BookPrintId { get; set; }
        public int WorkId { get; set; }
        public string? EditionName { get; set; }
        public string? Isbn { get; set; }
        public int? PageCount { get; set; }
        public int? PublisherId { get; set; }
        public string? CoverType { get; set; }
    }
}

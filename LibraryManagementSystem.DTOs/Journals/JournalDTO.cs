namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents academic journal data. </summary>
    public class JournalDTO
    {
        public int JournalId { get; set; }
        public string JournalName { get; set; } = string.Empty;
        public string? Issn { get; set; }
    }
}

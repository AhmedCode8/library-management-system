namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents the relationship between a work and an author. </summary>
    public class WorkAuthorDTO
    {
        public int WorkId { get; set; }
        public int AuthorId { get; set; }
        public string Role { get; set; } = string.Empty;
    }
}

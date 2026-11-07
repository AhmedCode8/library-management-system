using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents author data. </summary>
    public class AuthorDTO
    {
        public int AuthorId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Nationality { get; set; }
        public string? Bio { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents publisher data. </summary>
    public class PublisherDTO
    {
        public int PublisherId { get; set; }
        public string PublisherName { get; set; } = string.Empty;
        public int? EstablishmentYear { get; set; }
        public string? Country { get; set; }
        public string? Address { get; set; }
        public string? Website { get; set; }
        public string? ContactEmail { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

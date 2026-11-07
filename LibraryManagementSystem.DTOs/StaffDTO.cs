using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the roles for library staff members. </summary>
    public enum StaffRole
    {
        Admin,
        Librarian
    }

    /// <summary> Represents library staff member data. </summary>
    public class StaffDTO
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public StaffRole Role { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

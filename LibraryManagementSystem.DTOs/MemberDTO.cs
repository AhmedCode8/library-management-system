using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines member gender. </summary>
    public enum MemberGender
    {
        Male,
        Female
    }

    /// <summary> Defines membership status. </summary>
    public enum MembershipStatus
    {
        Active,
        Suspended,
        Expired
    }

    /// <summary> Represents library member data. </summary>
    public class MemberDTO
    {
        public int MemberId { get; set; }
        public string UniversityId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public MemberGender? Gender { get; set; }
        public int TypeId { get; set; }
        public MembershipStatus Status { get; set; } = MembershipStatus.Active;
        public DateTime RegistrationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

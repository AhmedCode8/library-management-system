namespace LibraryManagementSystem.DTOs
{
    /// <summary>
    /// Composite DTO combining member details with the associated membership type credit policy (mapped from an inner join query).
    /// </summary>
    public class MemberCreditSnapshotDTO
    {
        // 1. Core member fields
        public int MemberId { get; set; }
        public string UniversityId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public MemberGender? Gender { get; set; }
        public int TypeId { get; set; }
        public MembershipStatus Status { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // 2. Membership credit policy fields joined from member_types
        public string TypeName { get; set; } = string.Empty;
        public int MaxBooksAllowed { get; set; }
        public int LoanDurationDays { get; set; }
        public decimal DailyFineAmount { get; set; }
        public int MaxRenewals { get; set; }
    }
}
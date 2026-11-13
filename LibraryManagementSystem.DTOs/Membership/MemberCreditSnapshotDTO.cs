namespace LibraryManagementSystem.DTOs
{
    /// <summary>
    /// كلاس مركب يدمج تفاصيل العضو مع سياسة الفئة الائتمانية الخاصة به (يقابله استعلام Inner Join).
    /// </summary>
    public class MemberCreditSnapshotDTO
    {
        // 1. حقول بيانات العضو الأساسية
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

        // 2. حقول سياسة الفئة الائتمانية القادمة من جدول member_types عبر الـ Join
        public string TypeName { get; set; } = string.Empty;
        public int MaxBooksAllowed { get; set; }
        public int LoanDurationDays { get; set; }
        public decimal DailyFineAmount { get; set; }
        public int MaxRenewals { get; set; }
    }
}
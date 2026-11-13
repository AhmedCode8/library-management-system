namespace LibraryManagementSystem.DTOs
{
    /// <summary> Represents membership type and borrowing policy data. </summary>
    public class MemberTypeDTO
    {
        public int TypeId { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public int MaxBooksAllowed { get; set; }
        public int LoanDurationDays { get; set; }
        public decimal DailyFineAmount { get; set; } = 0.00m;
        public int MaxRenewals { get; set; } = 2;
    }
}

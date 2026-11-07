using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the status of a loan. </summary>
    public enum LoanStatus
    {
        OnGoing,
        Returned,
        Lost
    }

    /// <summary> Defines the physical condition of a returned book. </summary>
    public enum BookReturnCondition
    {
        Good,
        Damaged
    }

    /// <summary> Represents book loan transaction data. </summary>
    public class LoanDTO
    {
        public int LoanId { get; set; }
        public int ItemId { get; set; }
        public int MemberId { get; set; }
        public DateTime LoanDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.OnGoing;
        public int IssuedBy { get; set; }
        public int? ReceivedBy { get; set; }
        public int RenewalCount { get; set; } = 0;
        public BookReturnCondition? ReturnCondition { get; set; }
    }
}

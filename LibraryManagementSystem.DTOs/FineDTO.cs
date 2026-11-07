using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the types of library fines. </summary>
    public enum FineType
    {
        Late,
        Damage,
        Loss
    }

    /// <summary> Defines the payment status of a fine. </summary>
    public enum FinePaymentStatus
    {
        Unpaid,
        Partial,
        Paid
    }

    /// <summary> Represents fine and fee ledger data. </summary>
    public class FineDTO
    {
        public int FineId { get; set; }
        public int? LoanId { get; set; }
        public int MemberId { get; set; }
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; } = 0.00m;
        public FineType FineType { get; set; }
        public FinePaymentStatus PaymentStatus { get; set; } = FinePaymentStatus.Unpaid;
        public string? FineReasonNotes { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? PaidDate { get; set; }
    }
}

namespace LibraryManagementSystem.DTOs
{
    /// <summary>
    /// Composite read-only snapshot for OP-09 (Damaged Barcode Replacement).
    /// Combines physical item identity and bibliographic context with read-only circulation
    /// linkage proof (active loan and active READY reservation bound via surrogate key item_id).
    /// </summary>
    public class PhysicalItemBarcodeContextDTO
    {
        // 1. Physical item identity & operational status (dbo.physical_item)
        public int ItemId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public int BookPrintId { get; set; }
        public PhysicalItemStatus Status { get; set; }
        public string? ShelfLocation { get; set; }
        public bool IsActive { get; set; }
        public DateTime AddedDate { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // 2. Bibliographic identification (dbo.book_print + dbo.work + dbo.Publishers)
        public int WorkId { get; set; }
        public string WorkTitle { get; set; } = string.Empty;
        public string? EditionName { get; set; }
        public string? Isbn { get; set; }
        public string? PublisherName { get; set; }

        // 3. Surrogate-Key Circulation Linkage Proof (Read-Only from dbo.loans & dbo.reservations)
        public int TotalLoansCount { get; set; }
        public int? ActiveLoanId { get; set; }
        public int? ActiveLoanMemberId { get; set; }
        public string? ActiveLoanMemberName { get; set; }
        public DateTime? ActiveLoanDate { get; set; }
        public DateTime? ActiveLoanDueDate { get; set; }
        public int? ActiveReservationId { get; set; }
        public int? ActiveReservationMemberId { get; set; }

        // Convenience computed flags (no DB column)
        public bool HasActiveLoan => ActiveLoanId.HasValue;
        public bool HasActiveReservation => ActiveReservationId.HasValue;
    }
}

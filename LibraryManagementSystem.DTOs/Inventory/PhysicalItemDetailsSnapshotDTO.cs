using System;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DTOs.Inventory
{
    /// <summary>
    /// Composite DTO combining a physical inventory copy with its parent print edition,
    /// intellectual work metadata, and publisher info (4-table read snapshot).
    /// </summary>
    public class PhysicalItemDetailsSnapshotDTO
    {
        // 1. Physical item fields (dbo.physical_item)
        public int ItemId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public int BookPrintId { get; set; }
        public PhysicalItemStatus Status { get; set; }
        public string? ShelfLocation { get; set; }
        public string? ConditionNotes { get; set; }
        public decimal? Price { get; set; }
        public string? Source { get; set; }
        public bool IsActive { get; set; }
        public DateTime AddedDate { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // 2. Print edition fields (dbo.book_print — INNER JOIN)
        public int WorkId { get; set; }
        public string? EditionName { get; set; }
        public string? Isbn { get; set; }
        public string? CoverType { get; set; }

        // 3. Parent intellectual work fields (dbo.work — INNER JOIN)
        public string WorkTitle { get; set; } = string.Empty;
        public string? DeweyDecimal { get; set; }
        public bool IsWorkActive { get; set; }

        // 4. Publisher fields (dbo.Publishers — LEFT JOIN)
        public int? PublisherId { get; set; }
        public string? PublisherName { get; set; }
    }
}

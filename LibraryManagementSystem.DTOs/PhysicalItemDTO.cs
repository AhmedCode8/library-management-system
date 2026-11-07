using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the operational status of a physical item. </summary>
    public enum PhysicalItemStatus
    {
        Available,
        Borrowed,
        Damaged,
        Lost,
        Reserved
    }

    /// <summary> Represents physical item copy data. </summary>
    public class PhysicalItemDTO
    {
        public int ItemId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public int BookPrintId { get; set; }
        public PhysicalItemStatus Status { get; set; } = PhysicalItemStatus.Available;
        public string? ShelfLocation { get; set; }
        public string? ConditionNotes { get; set; }
        public decimal? Price { get; set; }
        public string? Source { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime AddedDate { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

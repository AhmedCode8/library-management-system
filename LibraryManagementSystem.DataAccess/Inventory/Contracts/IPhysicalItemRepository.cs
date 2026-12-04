using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IPhysicalItemRepository
    {
        // =========================================================================
        // 1. Core Provisioning & Metadata Write Operations (OP-08 — Strict No-DELETE)
        // =========================================================================
        int InsertPhysicalItem(PhysicalItemDTO dto);
        bool UpdatePhysicalItemMetadata(PhysicalItemDTO dto);

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================
        bool IsBarcodeTaken(string barcode, int? excludeItemId = null);
        bool ExistsById(int itemId);
        bool ExistsAndIsActive(int itemId);

        // =========================================================================
        // 3. Direct Reads, 4-Way Joined Snapshots & Inventory Search
        // =========================================================================
        PhysicalItemDTO? GetById(int itemId);
        PhysicalItemDTO? GetByBarcode(string barcode);
        PhysicalItemDetailsSnapshotDTO? GetItemDetailsById(int itemId);
        PhysicalItemDetailsSnapshotDTO? GetItemDetailsByBarcode(string barcode);
        IEnumerable<PhysicalItemDTO> GetByBookPrintId(int bookPrintId, bool activeOnly = false);
        IEnumerable<PhysicalItemDetailsSnapshotDTO> GetByWorkId(int workId, bool activeOnly = false);
        IEnumerable<PhysicalItemDetailsSnapshotDTO> SearchPhysicalItemsInventory(
            string? searchTerm = null,
            int? bookPrintId = null,
            int? workId = null,
            PhysicalItemStatus? status = null,
            bool? isActive = null);

        // =========================================================================
        // 4. Inventory Counts & Availability Metrics (Ready for OP-08 UI & OP-13)
        // =========================================================================
        int GetCountByBookPrintId(int bookPrintId, bool activeOnly = true);
        int GetAvailableCountByWorkId(int workId);

        // =========================================================================
        // 5. Damaged Barcode Replacement & Surrogate Identity Context (OP-09)
        // =========================================================================

        /// <summary>
        /// Surgically replaces the barcode of an active physical item while stamping updated_at = GETDATE().
        /// Never mutates item_id, book_print_id, status, or any linked loans/reservations records.
        /// </summary>
        bool ReplaceBarcode(int itemId, string newBarcode);

        /// <summary>
        /// Retrieves the physical item barcode replacement context (item + edition/work + active loan/reservation linkage)
        /// by surrogate primary key in a single round-trip.
        /// </summary>
        PhysicalItemBarcodeContextDTO? GetBarcodeContextById(int itemId);

        /// <summary>
        /// Retrieves the physical item barcode replacement context by scanning the current or newly replaced barcode
        /// (Unique Index Seek on dbo.physical_item.barcode).
        /// </summary>
        PhysicalItemBarcodeContextDTO? GetBarcodeContextByBarcode(string barcode);
    }
}

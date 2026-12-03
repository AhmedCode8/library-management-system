using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Inventory;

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
    }
}

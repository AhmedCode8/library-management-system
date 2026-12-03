using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IPhysicalItemService
    {
        // =========================================================================
        // 1. Core Provisioning & Inventory Metadata Management (OP-08)
        // =========================================================================
        Result<int> ProvisionPhysicalItem(PhysicalItemDTO dto);
        Result UpdatePhysicalItemMetadata(PhysicalItemDTO dto);

        // =========================================================================
        // 2. Direct Reads, Barcode Scanner Lookups & 4-Way Snapshots
        // =========================================================================
        Result<PhysicalItemDTO> GetItemById(int itemId);
        Result<PhysicalItemDTO> GetItemByBarcode(string barcode);
        Result<PhysicalItemDetailsSnapshotDTO> GetItemDetailsById(int itemId);
        Result<PhysicalItemDetailsSnapshotDTO> GetItemDetailsByBarcode(string barcode);
        Result<IEnumerable<PhysicalItemDTO>> GetItemsByBookPrintId(int bookPrintId, bool activeOnly = false);
        Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>> GetItemsByWorkId(int workId, bool activeOnly = false);
        IEnumerable<PhysicalItemDetailsSnapshotDTO> SearchPhysicalItemsInventory(
            string? searchTerm = null,
            int? bookPrintId = null,
            int? workId = null,
            PhysicalItemStatus? status = null,
            bool? isActive = null);

        // =========================================================================
        // 3. Inventory Counts & Availability Checks (OP-08 UI & OP-13)
        // =========================================================================
        Result<int> GetItemCountByBookPrintId(int bookPrintId, bool activeOnly = true);
        Result<int> GetAvailableCopyCountByWorkId(int workId);
    }
}

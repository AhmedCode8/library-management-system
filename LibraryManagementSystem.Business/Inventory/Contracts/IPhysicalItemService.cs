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

        // =========================================================================
        // 4. Damaged Barcode Replacement & Surrogate Identity Context (OP-09)
        // =========================================================================

        /// <summary>
        /// OP-09: Replaces a damaged barcode using the immutable surrogate ItemId while preserving
        /// all linked loans and reservations unchanged.
        /// </summary>
        Result ReplaceBarcodeByItemId(int itemId, string newBarcode);

        /// <summary>
        /// OP-09: Replaces a damaged barcode by scanning or entering the old barcode and the new barcode.
        /// </summary>
        Result ReplaceBarcodeByOldBarcode(string oldBarcode, string newBarcode);

        /// <summary>
        /// Retrieves item details alongside read-only active loan and reservation linkage context by ItemId.
        /// </summary>
        Result<PhysicalItemBarcodeContextDTO> GetBarcodeContextById(int itemId);

        /// <summary>
        /// Retrieves item details alongside read-only active loan and reservation linkage context by Barcode.
        /// </summary>
        Result<PhysicalItemBarcodeContextDTO> GetBarcodeContextByBarcode(string barcode);
    }
}

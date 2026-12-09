using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class PhysicalItemService : IPhysicalItemService
    {
        private readonly IWorkRepository _workRepo;
        private readonly IBookPrintRepository _bookPrintRepo;
        private readonly IPhysicalItemRepository _physicalItemRepo;

        public PhysicalItemService(
            IWorkRepository workRepo,
            IBookPrintRepository bookPrintRepo,
            IPhysicalItemRepository physicalItemRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            ArgumentNullException.ThrowIfNull(bookPrintRepo, nameof(bookPrintRepo));
            ArgumentNullException.ThrowIfNull(physicalItemRepo, nameof(physicalItemRepo));

            _workRepo = workRepo;
            _bookPrintRepo = bookPrintRepo;
            _physicalItemRepo = physicalItemRepo;
        }

        // =========================================================================
        // 1. Core Provisioning & Inventory Metadata Management (OP-08)
        // =========================================================================

        public Result<int> ProvisionPhysicalItem(PhysicalItemDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result<int>.Failure("Physical item payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: In-memory sanitization & DDL/business validation (Zero DB calls)
            PhysicalItemValidator.Sanitize(dto);
            Result validationResult = PhysicalItemValidator.ValidateForProvisioning(dto);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Station 3: Print edition existence & active parent work gate (via OP-07 snapshot)
            var snapshot = _bookPrintRepo.GetProvisioningSnapshot(dto.BookPrintId);
            if (snapshot == null)
            {
                return Result<int>.Failure("Target print edition was not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            if (!snapshot.Value.IsWorkActive)
            {
                return Result<int>.Failure(
                    "Cannot provision a physical item for an inactive intellectual work.",
                    "ERR_WORK_INACTIVE");
            }

            // Station 4: Proactive barcode uniqueness guard
            if (_physicalItemRepo.IsBarcodeTaken(dto.Barcode, excludeItemId: null))
            {
                return Result<int>.Failure(
                    $"Barcode '{dto.Barcode}' is already assigned to another physical item.",
                    "ERR_DUPLICATE_BARCODE");
            }

            // Station 5: Enforce sovereign provisioning defaults (Rules 1.2 & 1.3)
            dto.Status = PhysicalItemStatus.Available;
            dto.IsActive = true;
            dto.AddedDate = DateTime.Now;
            dto.UpdatedAt = null;

            // Station 6 & 7: Persist physical item and return generated ID
            int newItemId = _physicalItemRepo.InsertPhysicalItem(dto);

            return newItemId > 0
                ? Result<int>.Success(newItemId)
                : Result<int>.Failure("An error occurred while saving the physical item to the database.", "ERR_DB_INSERT");
        }

        public Result UpdatePhysicalItemMetadata(PhysicalItemDTO dto)
        {
            // Station 1: Null payload & item ID guard
            if (dto == null)
            {
                return Result.Failure("Physical item payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.ItemId <= 0)
            {
                return Result.Failure("Physical item ID must be a positive integer.", "ERR_INVALID_ITEM_ID");
            }

            // Station 2: In-memory sanitization & metadata validation (Zero DB calls)
            PhysicalItemValidator.Sanitize(dto);
            Result validationResult = PhysicalItemValidator.ValidateForMetadataUpdate(dto);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Station 3: Fetch existing physical item & verify active status
            PhysicalItemDTO? existing = _physicalItemRepo.GetById(dto.ItemId);
            if (existing == null)
            {
                return Result.Failure("Physical item not found.", "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            if (!existing.IsActive)
            {
                return Result.Failure(
                    "Cannot update metadata for an inactive physical item.",
                    "ERR_PHYSICAL_ITEM_INACTIVE");
            }

            // Station 4: Immutability & route-isolation guards (BookPrintId & Barcode)
            if (dto.BookPrintId > 0 && dto.BookPrintId != existing.BookPrintId)
            {
                return Result.Failure(
                    "Cannot reassign a physical item to a different print edition.",
                    "ERR_BOOK_PRINT_REASSIGNMENT_NOT_ALLOWED");
            }

            if (!string.IsNullOrWhiteSpace(dto.Barcode) &&
                !string.Equals(dto.Barcode, existing.Barcode, StringComparison.Ordinal))
            {
                return Result.Failure(
                    "Barcode cannot be modified through metadata update; use OP-09 barcode replacement instead.",
                    "ERR_BARCODE_CHANGE_USE_OP09");
            }

            // Station 5: Verify parent intellectual work is still active
            var snapshot = _bookPrintRepo.GetProvisioningSnapshot(existing.BookPrintId);
            if (snapshot == null)
            {
                return Result.Failure("Parent print edition was not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            if (!snapshot.Value.IsWorkActive)
            {
                return Result.Failure(
                    "Cannot update metadata for a physical item belonging to an inactive intellectual work.",
                    "ERR_WORK_INACTIVE");
            }

            // Station 6: Persist metadata update (updated_at stamped in SQL via GETDATE())
            bool isUpdated = _physicalItemRepo.UpdatePhysicalItemMetadata(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the physical item metadata.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 2. Direct Reads, Barcode Scanner Lookups & 4-Way Snapshots
        // =========================================================================

        public Result<PhysicalItemDTO> GetItemById(int itemId)
        {
            if (itemId <= 0)
            {
                return Result<PhysicalItemDTO>.Failure("Physical item ID must be a positive integer.", "ERR_INVALID_ITEM_ID");
            }

            PhysicalItemDTO? item = _physicalItemRepo.GetById(itemId);
            if (item == null)
            {
                return Result<PhysicalItemDTO>.Failure("Physical item not found.", "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemDTO>.Success(item);
        }

        public Result<PhysicalItemDTO> GetItemByBarcode(string barcode)
        {
            string normalizedBarcode = PhysicalItemValidator.NormalizeBarcode(barcode);
            Result barcodeValidation = PhysicalItemValidator.ValidateBarcode(normalizedBarcode);
            if (barcodeValidation.IsFailure)
            {
                return Result<PhysicalItemDTO>.Failure(barcodeValidation.ErrorMessage, barcodeValidation.ErrorCode);
            }

            PhysicalItemDTO? item = _physicalItemRepo.GetByBarcode(normalizedBarcode);
            if (item == null)
            {
                return Result<PhysicalItemDTO>.Failure("Physical item not found.", "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemDTO>.Success(item);
        }

        public Result<PhysicalItemDetailsSnapshotDTO> GetItemDetailsById(int itemId)
        {
            if (itemId <= 0)
            {
                return Result<PhysicalItemDetailsSnapshotDTO>.Failure(
                    "Physical item ID must be a positive integer.",
                    "ERR_INVALID_ITEM_ID");
            }

            PhysicalItemDetailsSnapshotDTO? details = _physicalItemRepo.GetItemDetailsById(itemId);
            if (details == null)
            {
                return Result<PhysicalItemDetailsSnapshotDTO>.Failure(
                    "Physical item not found.",
                    "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemDetailsSnapshotDTO>.Success(details);
        }

        public Result<PhysicalItemDetailsSnapshotDTO> GetItemDetailsByBarcode(string barcode)
        {
            string normalizedBarcode = PhysicalItemValidator.NormalizeBarcode(barcode);
            Result barcodeValidation = PhysicalItemValidator.ValidateBarcode(normalizedBarcode);
            if (barcodeValidation.IsFailure)
            {
                return Result<PhysicalItemDetailsSnapshotDTO>.Failure(
                    barcodeValidation.ErrorMessage,
                    barcodeValidation.ErrorCode);
            }

            PhysicalItemDetailsSnapshotDTO? details = _physicalItemRepo.GetItemDetailsByBarcode(normalizedBarcode);
            if (details == null)
            {
                return Result<PhysicalItemDetailsSnapshotDTO>.Failure(
                    "Physical item not found.",
                    "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemDetailsSnapshotDTO>.Success(details);
        }

        public Result<IEnumerable<PhysicalItemDTO>> GetItemsByBookPrintId(int bookPrintId, bool activeOnly = false)
        {
            if (bookPrintId <= 0)
            {
                return Result<IEnumerable<PhysicalItemDTO>>.Failure(
                    "Book print ID must be a positive integer.",
                    "ERR_INVALID_BOOK_PRINT_ID");
            }

            if (!_bookPrintRepo.ExistsById(bookPrintId))
            {
                return Result<IEnumerable<PhysicalItemDTO>>.Failure(
                    "Target print edition was not found.",
                    "ERR_BOOK_PRINT_NOT_FOUND");
            }

            return Result<IEnumerable<PhysicalItemDTO>>.Success(
                _physicalItemRepo.GetByBookPrintId(bookPrintId, activeOnly));
        }

        public Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>> GetItemsByWorkId(int workId, bool activeOnly = false)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>>.Failure(
                    "Work ID must be a positive integer.",
                    "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>>.Failure(
                    "Target intellectual work was not found.",
                    "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<PhysicalItemDetailsSnapshotDTO>>.Success(
                _physicalItemRepo.GetByWorkId(workId, activeOnly));
        }

        public IEnumerable<PhysicalItemDetailsSnapshotDTO> SearchPhysicalItemsInventory(string? searchTerm = null, int? bookPrintId = null, int? workId = null, PhysicalItemStatus? status = null, bool? isActive = null)
        {
            if (bookPrintId.HasValue && bookPrintId.Value <= 0)
            {
                return Enumerable.Empty<PhysicalItemDetailsSnapshotDTO>();
            }

            if (workId.HasValue && workId.Value <= 0)
            {
                return Enumerable.Empty<PhysicalItemDetailsSnapshotDTO>();
            }

            if (status.HasValue && !Enum.IsDefined(status.Value))
            {
                return Enumerable.Empty<PhysicalItemDetailsSnapshotDTO>();
            }

            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

            return _physicalItemRepo.SearchPhysicalItemsInventory(
                sanitizedTerm,
                bookPrintId,
                workId,
                status,
                isActive);
        }

        // =========================================================================
        // 3. Inventory Counts & Availability Checks (OP-08 UI & OP-13)
        // =========================================================================

        public Result<int> GetItemCountByBookPrintId(int bookPrintId, bool activeOnly = true)
        {
            if (bookPrintId <= 0)
            {
                return Result<int>.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            if (!_bookPrintRepo.ExistsById(bookPrintId))
            {
                return Result<int>.Failure("Target print edition was not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            return Result<int>.Success(_physicalItemRepo.GetCountByBookPrintId(bookPrintId, activeOnly));
        }

        public Result<int> GetAvailableCopyCountByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<int>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<int>.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<int>.Success(_physicalItemRepo.GetAvailableCountByWorkId(workId));
        }

        // =========================================================================
        // 4. Damaged Barcode Replacement & Surrogate Identity Context (OP-09)
        // =========================================================================

        public Result ReplaceBarcodeByItemId(int itemId, string newBarcode)
        {
            // Station 1: Item ID guard
            if (itemId <= 0)
            {
                return Result.Failure("Physical item ID must be a positive integer.", "ERR_INVALID_ITEM_ID");
            }

            // Station 2: Normalize and validate new barcode in memory (Zero DB calls)
            string normalizedNew = PhysicalItemValidator.NormalizeBarcode(newBarcode);
            Result validation = PhysicalItemValidator.ValidateBarcode(normalizedNew);
            if (validation.IsFailure)
            {
                return validation;
            }

            // Station 3: Fetch existing physical item
            PhysicalItemDTO? existing = _physicalItemRepo.GetById(itemId);
            if (existing == null)
            {
                return Result.Failure("Physical item not found.", "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            // Station 4: Execute unified defensive barcode replacement pipeline
            return ExecuteBarcodeReplacement(existing, normalizedNew);
        }

        public Result ReplaceBarcodeByOldBarcode(string oldBarcode, string newBarcode)
        {
            // Station 1: Normalize and validate both barcodes in memory (Zero DB calls)
            string normalizedOld = PhysicalItemValidator.NormalizeBarcode(oldBarcode);
            string normalizedNew = PhysicalItemValidator.NormalizeBarcode(newBarcode);
            Result validation = PhysicalItemValidator.ValidateBarcodeReplacement(normalizedOld, normalizedNew);
            if (validation.IsFailure)
            {
                return validation;
            }

            // Station 2: Fetch existing physical item by old barcode (Unique Index Seek)
            PhysicalItemDTO? existing = _physicalItemRepo.GetByBarcode(normalizedOld);
            if (existing == null)
            {
                return Result.Failure("Physical item not found.", "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            // Station 3: Execute unified defensive barcode replacement pipeline
            return ExecuteBarcodeReplacement(existing, normalizedNew);
        }

        public Result<PhysicalItemBarcodeContextDTO> GetBarcodeContextById(int itemId)
        {
            if (itemId <= 0)
            {
                return Result<PhysicalItemBarcodeContextDTO>.Failure(
                    "Physical item ID must be a positive integer.",
                    "ERR_INVALID_ITEM_ID");
            }

            PhysicalItemBarcodeContextDTO? context = _physicalItemRepo.GetBarcodeContextById(itemId);
            if (context == null)
            {
                return Result<PhysicalItemBarcodeContextDTO>.Failure(
                    "Physical item not found.",
                    "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemBarcodeContextDTO>.Success(context);
        }

        public Result<PhysicalItemBarcodeContextDTO> GetBarcodeContextByBarcode(string barcode)
        {
            string normalizedBarcode = PhysicalItemValidator.NormalizeBarcode(barcode);
            Result validation = PhysicalItemValidator.ValidateBarcode(normalizedBarcode);
            if (validation.IsFailure)
            {
                return Result<PhysicalItemBarcodeContextDTO>.Failure(validation.ErrorMessage, validation.ErrorCode);
            }

            PhysicalItemBarcodeContextDTO? context = _physicalItemRepo.GetBarcodeContextByBarcode(normalizedBarcode);
            if (context == null)
            {
                return Result<PhysicalItemBarcodeContextDTO>.Failure(
                    "Physical item not found.",
                    "ERR_PHYSICAL_ITEM_NOT_FOUND");
            }

            return Result<PhysicalItemBarcodeContextDTO>.Success(context);
        }

        private Result ExecuteBarcodeReplacement(PhysicalItemDTO existing, string normalizedNewBarcode)
        {
            // Station A: Active asset guard (OP-11 compatibility)
            if (!existing.IsActive)
            {
                return Result.Failure(
                    "Cannot replace the barcode of an inactive physical item.",
                    "ERR_PHYSICAL_ITEM_INACTIVE");
            }

            // Station B: Lost asset guard
            if (existing.Status == PhysicalItemStatus.Lost)
            {
                return Result.Failure(
                    "Cannot replace the barcode of a lost physical item.",
                    "ERR_PHYSICAL_ITEM_LOST");
            }

            // Station C: Non-identical barcode guard after normalization
            string normalizedExisting = PhysicalItemValidator.NormalizeBarcode(existing.Barcode);
            if (string.Equals(normalizedExisting, normalizedNewBarcode, StringComparison.Ordinal))
            {
                return Result.Failure(
                    "New barcode must be different from the current barcode.",
                    "ERR_BARCODE_UNCHANGED");
            }

            // Station D: Global barcode uniqueness guard (excluding current item_id)
            if (_physicalItemRepo.IsBarcodeTaken(normalizedNewBarcode, excludeItemId: existing.ItemId))
            {
                return Result.Failure(
                    $"Barcode '{normalizedNewBarcode}' is already assigned to another physical item.",
                    "ERR_DUPLICATE_BARCODE");
            }

            // Station E: Surgical update on dbo.physical_item only (preserves item_id, loans & reservations)
            bool isReplaced = _physicalItemRepo.ReplaceBarcode(existing.ItemId, normalizedNewBarcode);

            return isReplaced
                ? Result.Success()
                : Result.Failure("Failed to replace the physical item barcode.", "ERR_DB_UPDATE");
        }
    }
}

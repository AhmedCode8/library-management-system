using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class BookPrintService : IBookPrintService
    {
        private readonly IWorkRepository _workRepo;
        private readonly IWorkAuthorRepository _workAuthorRepo;
        private readonly IPublisherRepository _publisherRepo;
        private readonly IBookPrintRepository _bookPrintRepo;

        public BookPrintService(IWorkRepository workRepo, IWorkAuthorRepository workAuthorRepo, IPublisherRepository publisherRepo, IBookPrintRepository bookPrintRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            ArgumentNullException.ThrowIfNull(workAuthorRepo, nameof(workAuthorRepo));
            ArgumentNullException.ThrowIfNull(publisherRepo, nameof(publisherRepo));
            ArgumentNullException.ThrowIfNull(bookPrintRepo, nameof(bookPrintRepo));

            _workRepo = workRepo;
            _workAuthorRepo = workAuthorRepo;
            _publisherRepo = publisherRepo;
            _bookPrintRepo = bookPrintRepo;
        }

        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-07)
        // =========================================================================

        public Result<int> CreateBookPrint(BookPrintDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result<int>.Failure("Book print payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: In-memory sanitization & DDL/business validation (Zero DB calls)
            BookPrintValidator.Sanitize(dto);
            Result validationResult = BookPrintValidator.Validate(dto, requireWorkId: true);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Station 3: Parent work existence, active status, and Exclusive Subtype Routing Guard (BOOK_PRINT only)
            Result routingGuard = ValidateParentWorkForPrintBook(dto.WorkId);
            if (routingGuard.IsFailure)
            {
                return Result<int>.Failure(routingGuard.ErrorMessage, routingGuard.ErrorCode);
            }

            // Station 4: OP-04 Contributors Hard Gate (work must have at least one assigned contributor)
            if (!_workAuthorRepo.HasAnyContributors(dto.WorkId))
            {
                return Result<int>.Failure(
                    "Cannot create a print edition for an intellectual work that has no assigned contributors.",
                    "ERR_WORK_HAS_NO_CONTRIBUTORS");
            }

            // Station 5: Target publisher existence & active status guard
            if (!_publisherRepo.ExistsAndIsActive(dto.PublisherId!.Value))
            {
                return Result<int>.Failure(
                    "Target publisher was not found or is currently inactive.",
                    "ERR_PUBLISHER_NOT_FOUND_OR_INACTIVE");
            }

            // Station 6: Proactive ISBN uniqueness guard
            if (_bookPrintRepo.IsIsbnTaken(dto.Isbn!, excludeBookPrintId: null))
            {
                return Result<int>.Failure(
                    $"ISBN '{dto.Isbn}' is already registered for another print edition.",
                    "ERR_DUPLICATE_ISBN");
            }

            // Station 7 & 8: Persist print edition and return generated ID
            int newBookPrintId = _bookPrintRepo.InsertBookPrint(dto);

            return newBookPrintId > 0
                ? Result<int>.Success(newBookPrintId)
                : Result<int>.Failure("An error occurred while saving the print edition to the database.", "ERR_DB_INSERT");
        }

        public Result UpdateBookPrint(BookPrintDTO dto)
        {
            // Station 1: Null payload & book print ID guard
            if (dto == null)
            {
                return Result.Failure("Book print payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.BookPrintId <= 0)
            {
                return Result.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            // Station 2: In-memory sanitization & validation (WorkId may be omitted as 0 on update)
            BookPrintValidator.Sanitize(dto);
            Result validationResult = BookPrintValidator.Validate(dto, requireWorkId: false);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Station 3: Fetch existing print edition record
            BookPrintDTO? existing = _bookPrintRepo.GetById(dto.BookPrintId);
            if (existing == null)
            {
                return Result.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            // Station 4: Guard against reassigning the print edition to a different parent work
            if (dto.WorkId > 0 && dto.WorkId != existing.WorkId)
            {
                return Result.Failure(
                    "Cannot reassign a print edition to a different intellectual work.",
                    "ERR_WORK_REASSIGNMENT_NOT_ALLOWED");
            }

            // Station 5: Verify parent work is still active and of type BOOK_PRINT
            Result routingGuard = ValidateParentWorkForPrintBook(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            // Station 6: Verify target publisher exists and is active
            if (!_publisherRepo.ExistsAndIsActive(dto.PublisherId!.Value))
            {
                return Result.Failure(
                    "Target publisher was not found or is currently inactive.",
                    "ERR_PUBLISHER_NOT_FOUND_OR_INACTIVE");
            }

            // Station 7: Guard against duplicate ISBN excluding current print edition
            if (_bookPrintRepo.IsIsbnTaken(dto.Isbn!, excludeBookPrintId: dto.BookPrintId))
            {
                return Result.Failure(
                    $"ISBN '{dto.Isbn}' is already registered for another print edition.",
                    "ERR_DUPLICATE_ISBN");
            }

            // Station 8: Persist update
            bool isUpdated = _bookPrintRepo.UpdateBookPrint(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the print edition.", "ERR_DB_UPDATE");
        }

        public Result DeleteBookPrint(int bookPrintId)
        {
            if (bookPrintId <= 0)
            {
                return Result.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            BookPrintDTO? existing = _bookPrintRepo.GetById(bookPrintId);
            if (existing == null)
            {
                return Result.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            Result routingGuard = ValidateParentWorkForPrintBook(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            // Guarded Delete: block deletion if any physical inventory items exist (fk_pi_bookprint)
            if (_bookPrintRepo.HasLinkedPhysicalItems(bookPrintId))
            {
                return Result.Failure(
                    "Cannot delete a print edition that has linked physical items in inventory.",
                    "ERR_BOOK_PRINT_HAS_PHYSICAL_ITEMS");
            }

            bool isDeleted = _bookPrintRepo.DeleteBookPrint(bookPrintId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to delete the print edition.", "ERR_DB_DELETE");
        }

        // =========================================================================
        // 2. Direct Reads, 3-Way Snapshots & Printed Catalog Search
        // =========================================================================

        public Result<BookPrintDTO> GetBookPrintById(int bookPrintId)
        {
            if (bookPrintId <= 0)
            {
                return Result<BookPrintDTO>.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            BookPrintDTO? edition = _bookPrintRepo.GetById(bookPrintId);
            if (edition == null)
            {
                return Result<BookPrintDTO>.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            return Result<BookPrintDTO>.Success(edition);
        }

        public Result<BookPrintDetailsSnapshotDTO> GetBookPrintDetailsById(int bookPrintId)
        {
            if (bookPrintId <= 0)
            {
                return Result<BookPrintDetailsSnapshotDTO>.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            BookPrintDetailsSnapshotDTO? details = _bookPrintRepo.GetBookPrintDetailsById(bookPrintId);
            if (details == null)
            {
                return Result<BookPrintDetailsSnapshotDTO>.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            return Result<BookPrintDetailsSnapshotDTO>.Success(details);
        }

        public Result<BookPrintDTO> GetBookPrintByIsbn(string isbn)
        {
            string? normalizedIsbn = BookPrintValidator.NormalizeIsbn(isbn);
            Result isbnValidation = BookPrintValidator.ValidateIsbn(normalizedIsbn);
            if (isbnValidation.IsFailure)
            {
                return Result<BookPrintDTO>.Failure(isbnValidation.ErrorMessage, isbnValidation.ErrorCode);
            }

            BookPrintDTO? edition = _bookPrintRepo.GetByIsbn(normalizedIsbn!);
            if (edition == null)
            {
                return Result<BookPrintDTO>.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            return Result<BookPrintDTO>.Success(edition);
        }

        public Result<IEnumerable<BookPrintDTO>> GetEditionsByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<BookPrintDTO>>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<BookPrintDTO>>.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<BookPrintDTO>>.Success(_bookPrintRepo.GetByWorkId(workId));
        }

        public Result<IEnumerable<BookPrintDetailsSnapshotDTO>> GetEditionsByWorkIdWithDetails(int workId)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Success(_bookPrintRepo.GetEditionsByWorkIdWithDetails(workId));
        }

        public Result<IEnumerable<BookPrintDetailsSnapshotDTO>> GetEditionsByPublisherId(int publisherId, bool activeWorksOnly = true)
        {
            if (publisherId <= 0)
            {
                return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Failure("Publisher ID must be a positive integer.", "ERR_INVALID_PUBLISHER_ID");
            }

            if (!_publisherRepo.ExistsById(publisherId))
            {
                return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Failure("Publisher not found.", "ERR_PUBLISHER_NOT_FOUND");
            }

            return Result<IEnumerable<BookPrintDetailsSnapshotDTO>>.Success(_bookPrintRepo.GetEditionsByPublisherId(publisherId, activeWorksOnly));
        }

        public IEnumerable<BookPrintDetailsSnapshotDTO> SearchPrintedBooksCatalog(string? searchTerm = null, int? publisherId = null, string? coverType = null, bool? isWorkActive = null)
        {
            if (publisherId.HasValue && publisherId.Value <= 0)
            {
                return Enumerable.Empty<BookPrintDetailsSnapshotDTO>();
            }

            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            string? sanitizedCoverType = BookPrintValidator.NormalizeOptionalText(coverType);

            return _bookPrintRepo.SearchPrintedBooksCatalog(sanitizedTerm, publisherId, sanitizedCoverType, isWorkActive);
        }

        // =========================================================================
        // 3. Work-Level & Downstream Provisioning Guards (OP-08 / OP-12)
        // =========================================================================

        public Result<int> ValidateEditionForProvisioning(int bookPrintId)
        {
            if (bookPrintId <= 0)
            {
                return Result<int>.Failure("Book print ID must be a positive integer.", "ERR_INVALID_BOOK_PRINT_ID");
            }

            var snapshot = _bookPrintRepo.GetProvisioningSnapshot(bookPrintId);
            if (snapshot == null)
            {
                return Result<int>.Failure("Print edition not found.", "ERR_BOOK_PRINT_NOT_FOUND");
            }

            if (!snapshot.Value.IsWorkActive)
            {
                return Result<int>.Failure("Target intellectual work is inactive.", "ERR_WORK_INACTIVE");
            }

            return Result<int>.Success(snapshot.Value.WorkId);
        }

        public Result<bool> IsEditionDuplicateWarning(int workId, string? editionName, int? publisherId, int? excludeBookPrintId = null)
        {
            if (workId <= 0)
            {
                return Result<bool>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (publisherId.HasValue && publisherId.Value <= 0)
            {
                return Result<bool>.Failure("Publisher ID must be a positive integer.", "ERR_INVALID_PUBLISHER_ID");
            }

            string? normalizedEditionName = BookPrintValidator.NormalizeOptionalText(editionName);

            return Result<bool>.Success(
                _bookPrintRepo.IsEditionDuplicateForWork(workId, normalizedEditionName, publisherId, excludeBookPrintId));
        }

        public Result<int> GetEditionCountByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<int>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<int>.Success(_bookPrintRepo.GetCountByWorkId(workId));
        }

        public Result<bool> HasPrintEditions(int workId)
        {
            if (workId <= 0)
            {
                return Result<bool>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<bool>.Success(_bookPrintRepo.HasPrintEditionsForWork(workId));
        }

        // =========================================================================
        // 4. Internal Exclusive Subtype Routing Guard Helper
        // =========================================================================

        private Result ValidateParentWorkForPrintBook(int workId)
        {
            var snapshot = _workRepo.GetWorkRoutingSnapshot(workId);
            if (snapshot == null)
            {
                return Result.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            if (!snapshot.Value.IsActive)
            {
                return Result.Failure("Target intellectual work is inactive.", "ERR_WORK_INACTIVE");
            }

            if (snapshot.Value.ContentType != WorkContentType.BookPrint)
            {
                return Result.Failure(
                    "Cannot manage a print edition for a work whose content type is not BOOK_PRINT.",
                    "ERR_CONTENT_TYPE_MISMATCH");
            }

            return Result.Success();
        }
    }
}

using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.Business.Services
{
    public class BookElecService : IBookElecService
    {
        private readonly IWorkRepository _workRepo;
        private readonly IBookElecRepository _bookElecRepo;

        public BookElecService(IWorkRepository workRepo, IBookElecRepository bookElecRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            ArgumentNullException.ThrowIfNull(bookElecRepo, nameof(bookElecRepo));

            _workRepo = workRepo;
            _bookElecRepo = bookElecRepo;
        }

        // =========================================================================
        // OP-05: Create Electronic Book Manifestation (7-Station Defensive Pipeline)
        // =========================================================================
        public Result<int> CreateManifestation(BookElecDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result<int>.Failure("Electronic book payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: In-memory sanitization & DDL/format validation (Zero DB calls)
            BookElecValidator.Sanitize(dto);
            Result validationResult = BookElecValidator.Validate(dto, requireWorkId: true);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Station 3 & 4: Parent work existence, active status, and Exclusive Subtype Routing Guard
            Result routingGuard = ValidateParentWorkForElectronicBook(dto.WorkId);
            if (routingGuard.IsFailure)
            {
                return Result<int>.Failure(routingGuard.ErrorMessage, routingGuard.ErrorCode);
            }

            // Station 5: Proactive ISBN uniqueness guard
            if (_bookElecRepo.IsIsbnTaken(dto.Isbn!, excludeElecId: null))
            {
                return Result<int>.Failure($"ISBN '{dto.Isbn}' is already assigned to another electronic book.", "ERR_DUPLICATE_ISBN");
            }

            // Station 6: Proactive access URL uniqueness guard
            if (_bookElecRepo.IsAccessUrlTaken(dto.AccessUrl!, excludeElecId: null))
            {
                return Result<int>.Failure("The specified access URL is already assigned to another electronic book.", "ERR_DUPLICATE_ACCESS_URL");
            }

            // Station 7: Persist manifestation record
            int newElecId = _bookElecRepo.InsertBookElec(dto);

            return newElecId > 0
                ? Result<int>.Success(newElecId)
                : Result<int>.Failure("An error occurred while saving the electronic book manifestation.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // Update Electronic Book Manifestation Metadata
        // =========================================================================
        public Result UpdateManifestation(BookElecDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Electronic book payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.ElecId <= 0)
            {
                return Result.Failure("Electronic book ID must be a positive integer.", "ERR_INVALID_ELEC_ID");
            }

            BookElecValidator.Sanitize(dto);
            Result validationResult = BookElecValidator.Validate(dto, requireWorkId: false);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            BookElecDTO? existing = _bookElecRepo.GetById(dto.ElecId);
            if (existing == null)
            {
                return Result.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            // Guard against attempting to reassign the manifestation to a different parent work
            if (dto.WorkId > 0 && dto.WorkId != existing.WorkId)
            {
                return Result.Failure(
                    "Cannot reassign an electronic book manifestation to a different intellectual work.",
                    "ERR_WORK_REASSIGNMENT_NOT_ALLOWED");
            }

            // Verify parent work is still active and of type BOOK_ELEC
            Result routingGuard = ValidateParentWorkForElectronicBook(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            if (_bookElecRepo.IsIsbnTaken(dto.Isbn!, excludeElecId: dto.ElecId))
            {
                return Result.Failure($"ISBN '{dto.Isbn}' is already assigned to another electronic book.", "ERR_DUPLICATE_ISBN");
            }

            if (_bookElecRepo.IsAccessUrlTaken(dto.AccessUrl!, excludeElecId: dto.ElecId))
            {
                return Result.Failure("The specified access URL is already assigned to another electronic book.", "ERR_DUPLICATE_ACCESS_URL");
            }

            bool isUpdated = _bookElecRepo.UpdateBookElec(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the electronic book manifestation.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Surgical Access URL Migration
        // =========================================================================
        public Result UpdateAccessUrl(int elecId, string newAccessUrl)
        {
            if (elecId <= 0)
            {
                return Result.Failure("Electronic book ID must be a positive integer.", "ERR_INVALID_ELEC_ID");
            }

            string? normalizedUrl = BookElecValidator.NormalizeAccessUrl(newAccessUrl);
            Result urlValidation = BookElecValidator.ValidateAccessUrl(normalizedUrl);
            if (urlValidation.IsFailure)
            {
                return urlValidation;
            }

            BookElecDTO? existing = _bookElecRepo.GetById(elecId);
            if (existing == null)
            {
                return Result.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            Result routingGuard = ValidateParentWorkForElectronicBook(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            // Idempotent no-op if the normalized URL is identical to the currently stored URL
            if (string.Equals(existing.AccessUrl, normalizedUrl, StringComparison.Ordinal))
            {
                return Result.Success();
            }

            if (_bookElecRepo.IsAccessUrlTaken(normalizedUrl!, excludeElecId: elecId))
            {
                return Result.Failure("The specified access URL is already assigned to another electronic book.", "ERR_DUPLICATE_ACCESS_URL");
            }

            bool isUpdated = _bookElecRepo.UpdateAccessUrl(elecId, normalizedUrl!);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the electronic book access URL.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Delete Erroneous Manifestation
        // =========================================================================
        public Result DeleteManifestation(int elecId)
        {
            if (elecId <= 0)
            {
                return Result.Failure("Electronic book ID must be a positive integer.", "ERR_INVALID_ELEC_ID");
            }

            BookElecDTO? existing = _bookElecRepo.GetById(elecId);
            if (existing == null)
            {
                return Result.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            Result routingGuard = ValidateParentWorkForElectronicBook(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            bool isDeleted = _bookElecRepo.DeleteBookElec(elecId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to delete the electronic book manifestation.", "ERR_DB_DELETE");
        }

        // =========================================================================
        // Direct Reads, Joined Snapshots & Digital Catalog Search
        // =========================================================================
        public Result<BookElecDTO> GetManifestationById(int elecId)
        {
            if (elecId <= 0)
            {
                return Result<BookElecDTO>.Failure("Electronic book ID must be a positive integer.", "ERR_INVALID_ELEC_ID");
            }

            BookElecDTO? manifestation = _bookElecRepo.GetById(elecId);
            if (manifestation == null)
            {
                return Result<BookElecDTO>.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            return Result<BookElecDTO>.Success(manifestation);
        }

        public Result<BookElecDetailsSnapshotDTO> GetManifestationDetailsById(int elecId)
        {
            if (elecId <= 0)
            {
                return Result<BookElecDetailsSnapshotDTO>.Failure("Electronic book ID must be a positive integer.", "ERR_INVALID_ELEC_ID");
            }

            BookElecDetailsSnapshotDTO? details = _bookElecRepo.GetBookElecWithWorkById(elecId);
            if (details == null)
            {
                return Result<BookElecDetailsSnapshotDTO>.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            return Result<BookElecDetailsSnapshotDTO>.Success(details);
        }

        public Result<BookElecDTO> GetManifestationByIsbn(string isbn)
        {
            string? normalizedIsbn = BookElecValidator.NormalizeIsbn(isbn);
            Result isbnValidation = BookElecValidator.ValidateIsbn(normalizedIsbn);
            if (isbnValidation.IsFailure)
            {
                return Result<BookElecDTO>.Failure(isbnValidation.ErrorMessage, isbnValidation.ErrorCode);
            }

            BookElecDTO? manifestation = _bookElecRepo.GetByIsbn(normalizedIsbn!);
            if (manifestation == null)
            {
                return Result<BookElecDTO>.Failure("Electronic book manifestation not found.", "ERR_ELEC_NOT_FOUND");
            }

            return Result<BookElecDTO>.Success(manifestation);
        }

        public Result<IEnumerable<BookElecDTO>> GetManifestationsByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<BookElecDTO>>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<BookElecDTO>>.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<BookElecDTO>>.Success(_bookElecRepo.GetByWorkId(workId));
        }

        public IEnumerable<BookElecDetailsSnapshotDTO> SearchElectronicBooksCatalog(
            string? searchTerm = null,
            string? fileFormat = null,
            bool? drmProtection = null,
            bool? isWorkActive = null)
        {
            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            string? normalizedFormat = BookElecValidator.NormalizeFileFormat(fileFormat);

            return _bookElecRepo.SearchElectronicBooksCatalog(sanitizedTerm, normalizedFormat, drmProtection, isWorkActive);
        }

        // =========================================================================
        // Work-Level Manifestation Queries & Integrity Guards
        // =========================================================================
        public Result<int> GetManifestationCountByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<int>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<int>.Success(_bookElecRepo.GetCountByWorkId(workId));
        }

        public Result<bool> HasManifestations(int workId)
        {
            if (workId <= 0)
            {
                return Result<bool>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<bool>.Success(_bookElecRepo.HasManifestationsForWork(workId));
        }

        // =========================================================================
        // Internal Exclusive Subtype Routing Guard Helper
        // =========================================================================
        private Result ValidateParentWorkForElectronicBook(int workId)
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

            if (snapshot.Value.ContentType != WorkContentType.BookElec)
            {
                return Result.Failure(
                    "Cannot create an electronic book manifestation for a work whose content type is not BOOK_ELEC.",
                    "ERR_CONTENT_TYPE_MISMATCH");
            }

            return Result.Success();
        }
    }
}

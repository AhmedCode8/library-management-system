using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class PublisherService : IPublisherService
    {
        private readonly IPublisherRepository _publisherRepo;
        private readonly IBookPrintRepository _bookPrintRepo;

        public PublisherService(IPublisherRepository publisherRepo, IBookPrintRepository bookPrintRepo)
        {
            ArgumentNullException.ThrowIfNull(publisherRepo, nameof(publisherRepo));
            ArgumentNullException.ThrowIfNull(bookPrintRepo, nameof(bookPrintRepo));

            _publisherRepo = publisherRepo;
            _bookPrintRepo = bookPrintRepo;
        }

        // =========================================================================
        // 1. Create Publisher
        // =========================================================================
        public Result<int> CreatePublisher(PublisherDTO dto)
        {
            if (dto == null)
            {
                return Result<int>.Failure("Publisher payload cannot be null.", "ERR_NULL_DTO");
            }

            // Step 1: Sanitize and validate fields against DDL bounds in memory
            DateTime now = DateTime.Now;
            PublisherValidator.Sanitize(dto);
            Result validationResult = PublisherValidator.Validate(dto, now.Year);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Guard against duplicate publisher identity (PublisherName + Country)
            if (_publisherRepo.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, excludePublisherId: null))
            {
                return Result<int>.Failure(
                    $"A publisher named '{dto.PublisherName}' with the same country already exists.",
                    "ERR_DUPLICATE_PUBLISHER");
            }

            // Step 3: Enforce server-controlled lifecycle defaults
            dto.IsActive = true;
            dto.CreatedAt = now;
            dto.UpdatedAt = null;

            // Step 4: Persist publisher record
            int newPublisherId = _publisherRepo.InsertPublisher(dto);

            return newPublisherId > 0
                ? Result<int>.Success(newPublisherId)
                : Result<int>.Failure("An error occurred while saving the publisher to the database.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // 2. Update Publisher
        // =========================================================================
        public Result UpdatePublisher(PublisherDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Publisher payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.PublisherId <= 0)
            {
                return Result.Failure("Publisher ID must be a positive integer.", "ERR_INVALID_PUBLISHER_ID");
            }

            // Step 1: Sanitize and validate fields in memory
            PublisherValidator.Sanitize(dto);
            Result validationResult = PublisherValidator.Validate(dto, DateTime.Now.Year);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Step 2: Verify publisher exists and is currently active
            PublisherDTO? existingPublisher = _publisherRepo.GetById(dto.PublisherId);
            if (existingPublisher == null)
            {
                return Result.Failure("Publisher not found.", "ERR_PUBLISHER_NOT_FOUND");
            }

            if (!existingPublisher.IsActive)
            {
                return Result.Failure("Cannot update an inactive publisher.", "ERR_PUBLISHER_INACTIVE");
            }

            // Step 3: Guard against duplicate identity excluding current publisher
            if (_publisherRepo.IsPublisherIdentityTaken(dto.PublisherName, dto.Country, excludePublisherId: dto.PublisherId))
            {
                return Result.Failure(
                    $"A publisher named '{dto.PublisherName}' with the same country already exists.",
                    "ERR_DUPLICATE_PUBLISHER");
            }

            // Step 4: Persist updates
            bool isUpdated = _publisherRepo.UpdatePublisher(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("No publisher records were updated.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 3. Lifecycle Control (Strict No-DELETE Policy)
        // =========================================================================
        public Result ChangePublisherStatus(int publisherId, bool isActive)
        {
            if (publisherId <= 0)
            {
                return Result.Failure("Publisher ID must be a positive integer.", "ERR_INVALID_PUBLISHER_ID");
            }

            PublisherDTO? existingPublisher = _publisherRepo.GetById(publisherId);
            if (existingPublisher == null)
            {
                return Result.Failure("Publisher not found.", "ERR_PUBLISHER_NOT_FOUND");
            }

            // Idempotent no-op if the publisher is already in the requested status
            if (existingPublisher.IsActive == isActive)
            {
                return Result.Success();
            }

            // Block deactivation if the publisher is still linked to active intellectual works
            if (!isActive && _bookPrintRepo.HasLinkedActiveWorksForPublisher(publisherId))
            {
                return Result.Failure(
                    "Cannot deactivate a publisher who is linked to print editions of active intellectual works.",
                    "ERR_PUBLISHER_HAS_ACTIVE_WORKS");
            }

            bool isUpdated = _publisherRepo.SetPublisherActiveStatus(publisherId, isActive);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update publisher status.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 4. Read, Catalog Search & OP-07 UI Lookup
        // =========================================================================
        public Result<PublisherDTO> GetPublisherById(int publisherId)
        {
            if (publisherId <= 0)
            {
                return Result<PublisherDTO>.Failure("Publisher ID must be a positive integer.", "ERR_INVALID_PUBLISHER_ID");
            }

            PublisherDTO? publisher = _publisherRepo.GetById(publisherId);
            if (publisher == null)
            {
                return Result<PublisherDTO>.Failure("Publisher not found.", "ERR_PUBLISHER_NOT_FOUND");
            }

            return Result<PublisherDTO>.Success(publisher);
        }

        public IEnumerable<PublisherDTO> SearchPublishersCatalog(string? searchTerm = null, string? country = null, bool? isActive = null)
        {
            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            string? sanitizedCountry = string.IsNullOrWhiteSpace(country) ? null : country.Trim();

            return _publisherRepo.SearchPublishers(sanitizedTerm, sanitizedCountry, isActive);
        }

        public IEnumerable<(int PublisherId, string PublisherName, string? Country)> GetActivePublishersLookup(string? searchTerm = null)
        {
            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

            return _publisherRepo.GetActivePublishersLookup(sanitizedTerm);
        }
    }
}

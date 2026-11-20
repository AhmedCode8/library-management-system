using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Business.Services
{
    public class AuthorService : IAuthorService
    {
        private readonly IAuthorRepository _authorRepo;
        private readonly IWorkAuthorRepository _workAuthorRepo;

        public AuthorService(IAuthorRepository authorRepo, IWorkAuthorRepository workAuthorRepo)
        {
            ArgumentNullException.ThrowIfNull(authorRepo, nameof(authorRepo));
            ArgumentNullException.ThrowIfNull(workAuthorRepo, nameof(workAuthorRepo));

            _authorRepo = authorRepo;
            _workAuthorRepo = workAuthorRepo;
        }

        // =========================================================================
        // 1. Create Author
        // =========================================================================
        public Result<int> CreateAuthor(AuthorDTO dto)
        {
            if (dto == null)
            {
                return Result<int>.Failure("Author payload cannot be null.", "ERR_NULL_DTO");
            }

            // Step 1: Sanitize and validate fields against DDL bounds in memory
            AuthorValidator.Sanitize(dto);
            Result validationResult = AuthorValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Guard against duplicate author identity (FullName + Nationality)
            if (_authorRepo.IsAuthorIdentityTaken(dto.FullName, dto.Nationality, null))
            {
                return Result<int>.Failure($"An author named '{dto.FullName}' with the same nationality already exists.", "ERR_DUPLICATE_AUTHOR");
            }

            // Step 3: Enforce server-controlled lifecycle defaults
            dto.IsActive = true;
            dto.CreatedAt = DateTime.Now;
            dto.UpdatedAt = null;

            // Step 4: Persist author record
            int newAuthorId = _authorRepo.InsertAuthor(dto);

            return newAuthorId > 0
                ? Result<int>.Success(newAuthorId)
                : Result<int>.Failure("An error occurred while saving the author to the database.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // 2. Update Author
        // =========================================================================
        public Result UpdateAuthor(AuthorDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Author payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.AuthorId <= 0)
            {
                return Result.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            // Step 1: Sanitize and validate fields in memory
            AuthorValidator.Sanitize(dto);
            Result validationResult = AuthorValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Step 2: Verify author exists and is currently active
            AuthorDTO? existingAuthor = _authorRepo.GetById(dto.AuthorId);
            if (existingAuthor == null)
            {
                return Result.Failure("Author not found.", "ERR_AUTHOR_NOT_FOUND");
            }

            if (!existingAuthor.IsActive)
            {
                return Result.Failure("Cannot update an inactive author.", "ERR_AUTHOR_INACTIVE");
            }

            // Step 3: Guard against duplicate identity excluding current author
            if (_authorRepo.IsAuthorIdentityTaken(dto.FullName, dto.Nationality, dto.AuthorId))
            {
                return Result.Failure($"An author named '{dto.FullName}' with the same nationality already exists.", "ERR_DUPLICATE_AUTHOR");
            }

            // Step 4: Persist updates
            bool isUpdated = _authorRepo.UpdateAuthor(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("No author records were updated.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 3. Lifecycle Control (Strict No-DELETE Policy)
        // =========================================================================
        public Result ChangeAuthorStatus(int authorId, bool isActive)
        {
            if (authorId <= 0)
            {
                return Result.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            AuthorDTO? existingAuthor = _authorRepo.GetById(authorId);
            if (existingAuthor == null)
            {
                return Result.Failure("Author not found.", "ERR_AUTHOR_NOT_FOUND");
            }

            // Idempotent no-op if the author is already in the requested status
            if (existingAuthor.IsActive == isActive)
            {
                return Result.Success();
            }

            // Block deactivation if the author is still linked to active intellectual works
            if (!isActive && _workAuthorRepo.HasLinkedActiveWorks(authorId))
            {
                return Result.Failure("Cannot deactivate an author who is linked to active intellectual works.", "ERR_AUTHOR_HAS_ACTIVE_WORKS");
            }

            bool isUpdated = _authorRepo.SetAuthorActiveStatus(authorId, isActive);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update author status.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 4. Read & Catalog Search
        // =========================================================================
        public Result<AuthorDTO> GetAuthorById(int authorId)
        {
            if (authorId <= 0)
            {
                return Result<AuthorDTO>.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            AuthorDTO? author = _authorRepo.GetById(authorId);
            if (author == null)
            {
                return Result<AuthorDTO>.Failure("Author not found.", "ERR_AUTHOR_NOT_FOUND");
            }

            return Result<AuthorDTO>.Success(author);
        }

        public IEnumerable<AuthorDTO> SearchAuthorsCatalog(string? searchTerm = null, string? nationality = null, bool? isActive = null)
        {
            searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            nationality = string.IsNullOrWhiteSpace(nationality) ? null : nationality.Trim();

            return _authorRepo.SearchAuthors(searchTerm, nationality, isActive);
        }
    }
}

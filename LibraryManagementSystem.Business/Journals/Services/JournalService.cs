using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class JournalService : IJournalService
    {
        private readonly IJournalRepository _journalRepo;

        public JournalService(IJournalRepository journalRepo)
        {
            ArgumentNullException.ThrowIfNull(journalRepo, nameof(journalRepo));
            _journalRepo = journalRepo;
        }

        // =========================================================================
        // 1. Create Academic Journal (5-Station Defensive Pipeline)
        // =========================================================================
        public Result<int> CreateJournal(JournalDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result<int>.Failure("Journal payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: In-memory sanitization & DDL/format validation (Zero DB calls)
            JournalValidator.Sanitize(dto);
            Result validationResult = JournalValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Station 3: Conditional ISSN uniqueness guard (only when ISSN is provided)
            if (dto.Issn != null && _journalRepo.IsIssnTaken(dto.Issn, excludeJournalId: null))
            {
                return Result<int>.Failure($"ISSN '{dto.Issn}' is already assigned to another academic journal.", "ERR_DUPLICATE_ISSN");
            }

            // Station 4: Journal name uniqueness guard
            if (_journalRepo.IsJournalNameTaken(dto.JournalName, excludeJournalId: null))
            {
                return Result<int>.Failure($"An academic journal named '{dto.JournalName}' already exists.", "ERR_DUPLICATE_JOURNAL_NAME");
            }

            // Station 5: Persist journal record
            int newJournalId = _journalRepo.InsertJournal(dto);

            return newJournalId > 0
                ? Result<int>.Success(newJournalId)
                : Result<int>.Failure("An error occurred while saving the academic journal.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // 2. Update Academic Journal
        // =========================================================================
        public Result UpdateJournal(JournalDTO dto)
        {
            if (dto == null)
            {
                return Result.Failure("Journal payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.JournalId <= 0)
            {
                return Result.Failure("Journal ID must be a positive integer.", "ERR_INVALID_JOURNAL_ID");
            }

            JournalValidator.Sanitize(dto);
            Result validationResult = JournalValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            if (!_journalRepo.ExistsById(dto.JournalId))
            {
                return Result.Failure("Academic journal not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            if (dto.Issn != null && _journalRepo.IsIssnTaken(dto.Issn, excludeJournalId: dto.JournalId))
            {
                return Result.Failure($"ISSN '{dto.Issn}' is already assigned to another academic journal.", "ERR_DUPLICATE_ISSN");
            }

            if (_journalRepo.IsJournalNameTaken(dto.JournalName, excludeJournalId: dto.JournalId))
            {
                return Result.Failure($"An academic journal named '{dto.JournalName}' already exists.", "ERR_DUPLICATE_JOURNAL_NAME");
            }

            bool isUpdated = _journalRepo.UpdateJournal(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the academic journal.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // 3. Guarded Delete Academic Journal
        // =========================================================================
        public Result DeleteJournal(int journalId)
        {
            if (journalId <= 0)
            {
                return Result.Failure("Journal ID must be a positive integer.", "ERR_INVALID_JOURNAL_ID");
            }

            if (!_journalRepo.ExistsById(journalId))
            {
                return Result.Failure("Academic journal not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            if (_journalRepo.HasLinkedArticles(journalId))
            {
                return Result.Failure(
                    "Cannot delete an academic journal that has linked articles.",
                    "ERR_JOURNAL_HAS_LINKED_ARTICLES");
            }

            bool isDeleted = _journalRepo.DeleteJournal(journalId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to delete the academic journal.", "ERR_DB_DELETE");
        }

        // =========================================================================
        // 4. Direct Reads & Catalog Lookups
        // =========================================================================
        public Result<JournalDTO> GetJournalById(int journalId)
        {
            if (journalId <= 0)
            {
                return Result<JournalDTO>.Failure("Journal ID must be a positive integer.", "ERR_INVALID_JOURNAL_ID");
            }

            JournalDTO? journal = _journalRepo.GetById(journalId);
            if (journal == null)
            {
                return Result<JournalDTO>.Failure("Academic journal not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            return Result<JournalDTO>.Success(journal);
        }

        public Result<JournalDTO> GetJournalByIssn(string issn)
        {
            string? normalizedIssn = JournalValidator.NormalizeIssn(issn);
            Result issnValidation = JournalValidator.ValidateIssnFormat(normalizedIssn);
            if (issnValidation.IsFailure)
            {
                return Result<JournalDTO>.Failure(issnValidation.ErrorMessage, issnValidation.ErrorCode);
            }

            JournalDTO? journal = _journalRepo.GetByIssn(normalizedIssn!);
            if (journal == null)
            {
                return Result<JournalDTO>.Failure("Academic journal not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            return Result<JournalDTO>.Success(journal);
        }

        public IEnumerable<JournalDTO> SearchJournals(string? searchTerm = null)
        {
            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            return _journalRepo.SearchJournals(sanitizedTerm);
        }

        public IEnumerable<JournalDTO> GetAllJournals()
        {
            return _journalRepo.GetAllJournals();
        }
    }
}

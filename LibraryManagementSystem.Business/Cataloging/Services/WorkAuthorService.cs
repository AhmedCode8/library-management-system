using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Business.Services
{
    public class WorkAuthorService : IWorkAuthorService
    {
        private readonly IWorkRepository _workRepo;
        private readonly IAuthorRepository _authorRepo;
        private readonly IWorkAuthorRepository _workAuthorRepo;

        public WorkAuthorService(
            IWorkRepository workRepo,
            IAuthorRepository authorRepo,
            IWorkAuthorRepository workAuthorRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            ArgumentNullException.ThrowIfNull(authorRepo, nameof(authorRepo));
            ArgumentNullException.ThrowIfNull(workAuthorRepo, nameof(workAuthorRepo));

            _workRepo = workRepo;
            _authorRepo = authorRepo;
            _workAuthorRepo = workAuthorRepo;
        }

        // =========================================================================
        // OP-04: Assign Contributor to Intellectual Work (6-Station Pipeline)
        // =========================================================================
        public Result AssignContributor(WorkAuthorDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result.Failure("Work-author assignment payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: Deep role normalization & in-memory validation (Zero DB calls)
            WorkAuthorValidator.Sanitize(dto);
            Result validationResult = WorkAuthorValidator.Validate(dto);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Station 3: OP-03 Gate — verify intellectual work exists and is active
            if (!_workRepo.ExistsAndIsActive(dto.WorkId))
            {
                return Result.Failure("Target intellectual work does not exist or is inactive.", "ERR_WORK_NOT_FOUND_OR_INACTIVE");
            }

            // Station 4: Author Gate — verify author exists and is active
            if (!_authorRepo.ExistsAndIsActive(dto.AuthorId))
            {
                return Result.Failure("Selected author does not exist or is inactive.", "ERR_AUTHOR_NOT_FOUND_OR_INACTIVE");
            }

            // Station 5: Composite triplet guard — reject exact (WorkId, AuthorId, Role) duplicate
            if (_workAuthorRepo.ExistsAssignment(dto.WorkId, dto.AuthorId, dto.Role))
            {
                return Result.Failure("This author is already assigned to this work with the same role.", "ERR_DUPLICATE_CONTRIBUTOR_ROLE");
            }

            // Station 6: Persist assignment to dbo.work_authors
            bool isInserted = _workAuthorRepo.InsertWorkAuthor(dto);

            return isInserted
                ? Result.Success()
                : Result.Failure("An error occurred while assigning the contributor to the work.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // Remove Contributor Assignment
        // =========================================================================
        public Result RemoveContributor(int workId, int authorId, string role)
        {
            if (workId <= 0)
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (authorId <= 0)
            {
                return Result.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            string normalizedRole = WorkAuthorValidator.NormalizeRole(role);
            Result roleValidation = WorkAuthorValidator.ValidateRole(normalizedRole);
            if (roleValidation.IsFailure)
            {
                return roleValidation;
            }

            if (!_workAuthorRepo.ExistsAssignment(workId, authorId, normalizedRole))
            {
                return Result.Failure("The specified contributor assignment does not exist.", "ERR_ASSIGNMENT_NOT_FOUND");
            }

            bool isDeleted = _workAuthorRepo.DeleteWorkAuthor(workId, authorId, normalizedRole);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to remove the contributor assignment.", "ERR_DB_DELETE");
        }

        // =========================================================================
        // Update Contributor Role In Place
        // =========================================================================
        public Result UpdateContributorRole(int workId, int authorId, string oldRole, string newRole)
        {
            if (workId <= 0)
            {
                return Result.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (authorId <= 0)
            {
                return Result.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            string normalizedOldRole = WorkAuthorValidator.NormalizeRole(oldRole);
            Result oldRoleValidation = WorkAuthorValidator.ValidateRole(normalizedOldRole);
            if (oldRoleValidation.IsFailure)
            {
                return oldRoleValidation;
            }

            string normalizedNewRole = WorkAuthorValidator.NormalizeRole(newRole);
            Result newRoleValidation = WorkAuthorValidator.ValidateRole(normalizedNewRole);
            if (newRoleValidation.IsFailure)
            {
                return newRoleValidation;
            }

            if (!_workRepo.ExistsAndIsActive(workId))
            {
                return Result.Failure("Target intellectual work does not exist or is inactive.", "ERR_WORK_NOT_FOUND_OR_INACTIVE");
            }

            if (!_workAuthorRepo.ExistsAssignment(workId, authorId, normalizedOldRole))
            {
                return Result.Failure("The specified contributor assignment does not exist.", "ERR_ASSIGNMENT_NOT_FOUND");
            }

            // Idempotent no-op when the normalized role is byte-for-byte identical
            if (string.Equals(normalizedOldRole, normalizedNewRole, StringComparison.Ordinal))
            {
                return Result.Success();
            }

            // Check duplicate target role only when changing to a distinct role (avoid self-collision on case-only fixes in CI collation)
            if (!string.Equals(normalizedOldRole, normalizedNewRole, StringComparison.OrdinalIgnoreCase)
                && _workAuthorRepo.ExistsAssignment(workId, authorId, normalizedNewRole))
            {
                return Result.Failure("This author is already assigned to this work with the same role.", "ERR_DUPLICATE_CONTRIBUTOR_ROLE");
            }

            bool isUpdated = _workAuthorRepo.UpdateContributorRole(workId, authorId, normalizedOldRole, normalizedNewRole);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the contributor role.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Joined Snapshot Reads & Lookups
        // =========================================================================
        public Result<IEnumerable<WorkContributorSnapshotDTO>> GetWorkContributors(int workId)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<WorkContributorSnapshotDTO>>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<WorkContributorSnapshotDTO>>.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<WorkContributorSnapshotDTO>>.Success(_workAuthorRepo.GetContributorsByWorkId(workId));
        }

        public Result<IEnumerable<AuthorWorkSnapshotDTO>> GetAuthorWorks(int authorId, bool activeWorksOnly = true)
        {
            if (authorId <= 0)
            {
                return Result<IEnumerable<AuthorWorkSnapshotDTO>>.Failure("Author ID must be a positive integer.", "ERR_INVALID_AUTHOR_ID");
            }

            if (_authorRepo.GetById(authorId) == null)
            {
                return Result<IEnumerable<AuthorWorkSnapshotDTO>>.Failure("Author not found.", "ERR_AUTHOR_NOT_FOUND");
            }

            return Result<IEnumerable<AuthorWorkSnapshotDTO>>.Success(_workAuthorRepo.GetWorksByAuthorId(authorId, activeWorksOnly));
        }

        public IEnumerable<string> GetDistinctRolesLookup()
        {
            return _workAuthorRepo.GetDistinctRolesLookup();
        }

        // =========================================================================
        // Integrity Guard (OP-06 & OP-07 Prerequisite)
        // =========================================================================
        public Result<bool> HasContributors(int workId)
        {
            if (workId <= 0)
            {
                return Result<bool>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<bool>.Success(_workAuthorRepo.HasAnyContributors(workId));
        }
    }
}

using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class WorkService : IWorkService
    {
        private readonly IWorkRepository _workRepo;

        public WorkService(IWorkRepository workRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            _workRepo = workRepo;
        }

        // =========================================================================
        // OP-03: Create New Intellectual Work
        // =========================================================================
        public Result<int> CreateWork(WorkDTO dto)
        {
            if (dto == null)
                return Result<int>.Failure("Work payload cannot be null.", "ERR_NULL_DTO");

            DateTime now = DateTime.Now;

            // Step 1: Sanitize and validate fields against DDL bounds in memory
            WorkValidator.Sanitize(dto);
            Result validationResult = WorkValidator.Validate(dto, now.Year);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Step 2: Verify parent work exists and is active (if linking to a parent)
            if (dto.ParentWorkId.HasValue && !_workRepo.ExistsAndIsActive(dto.ParentWorkId.Value))
            {
                return Result<int>.Failure("The selected parent work does not exist or is inactive.", "ERR_INVALID_PARENT_WORK");
            }

            // Step 3: Prevent duplicate title & content type under the same parent
            if (_workRepo.IsTitleTakenUnderParent(dto.Title, dto.ParentWorkId, dto.ContentType, null))
            {
                return Result<int>.Failure($"A work titled '{dto.Title}' with type '{dto.ContentType}' already exists under the specified parent.", "ERR_DUPLICATE_TITLE");
            }

            // Step 4: Enforce server-controlled lifecycle defaults
            dto.IsActive = true;
            dto.CreatedAt = now;
            dto.UpdatedAt = null;

            // Step 5: Persist work record
            int newWorkId = _workRepo.InsertWork(dto);

            return newWorkId > 0
                ? Result<int>.Success(newWorkId)
                : Result<int>.Failure("An error occurred while saving the work to the database.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // OP-03: Update Work Metadata & Hierarchy
        // =========================================================================
        public Result UpdateWork(WorkDTO dto)
        {
            if (dto == null || dto.WorkId <= 0)
                return Result.Failure("Work data is invalid or WorkId is missing.", "ERR_INVALID_DTO");

            // Step 1: Sanitize and validate input format in memory
            WorkValidator.Sanitize(dto);
            Result validationResult = WorkValidator.Validate(dto, DateTime.Now.Year);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Step 2: Verify work exists, is active, and ContentType has not been mutated
            var snapshot = _workRepo.GetWorkRoutingSnapshot(dto.WorkId);
            if (snapshot == null)
            {
                return Result.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            if (!snapshot.Value.IsActive)
            {
                return Result.Failure("Cannot update an inactive work.", "ERR_WORK_INACTIVE");
            }

            if (snapshot.Value.ContentType != dto.ContentType)
            {
                return Result.Failure("Content type cannot be changed after work creation.", "ERR_IMMUTABLE_CONTENT_TYPE");
            }

            // Step 3: Validate parent link, active parent status, and circular reference guard
            if (dto.ParentWorkId.HasValue)
            {
                if (dto.ParentWorkId.Value == dto.WorkId)
                {
                    return Result.Failure("A work cannot be assigned as its own parent.", "ERR_SELF_PARENT");
                }

                if (!_workRepo.ExistsAndIsActive(dto.ParentWorkId.Value))
                {
                    return Result.Failure("The selected parent work does not exist or is inactive.", "ERR_INVALID_PARENT_WORK");
                }

                if (_workRepo.CreatesCircularReference(dto.WorkId, dto.ParentWorkId.Value))
                {
                    return Result.Failure("Moving this work under the selected parent would create a circular reference.", "ERR_CIRCULAR_REFERENCE");
                }
            }

            // Step 4: Enforce title uniqueness under target parent excluding current work
            if (_workRepo.IsTitleTakenUnderParent(dto.Title, dto.ParentWorkId, snapshot.Value.ContentType, dto.WorkId))
            {
                return Result.Failure($"A work titled '{dto.Title}' with type '{snapshot.Value.ContentType}' already exists under the specified parent.", "ERR_DUPLICATE_TITLE");
            }

            // Step 5: Persist updates
            bool isUpdated = _workRepo.UpdateWork(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("No work records were updated.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Hierarchy Management: Detach Child Work from Parent
        // =========================================================================
        public Result DetachFromParent(int workId)
        {
            if (workId <= 0)
                return Result.Failure("Invalid work ID.", "ERR_INVALID_ID");

            WorkDTO? existingWork = _workRepo.GetById(workId);
            if (existingWork == null)
            {
                return Result.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            if (!existingWork.IsActive)
            {
                return Result.Failure("Cannot detach an inactive work.", "ERR_WORK_INACTIVE");
            }

            if (existingWork.ParentWorkId == null)
            {
                return Result.Success();
            }

            if (_workRepo.IsTitleTakenUnderParent(existingWork.Title, null, existingWork.ContentType, workId))
            {
                return Result.Failure($"A root work titled '{existingWork.Title}' with type '{existingWork.ContentType}' already exists.", "ERR_DUPLICATE_TITLE");
            }

            bool isDetached = _workRepo.DetachFromParent(workId);

            return isDetached
                ? Result.Success()
                : Result.Failure("Failed to detach the work from its parent.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Read & Tree Traversal
        // =========================================================================
        public Result<WorkDTO> GetWorkById(int workId)
        {
            if (workId <= 0)
                return Result<WorkDTO>.Failure("Invalid work ID.", "ERR_INVALID_ID");

            WorkDTO? work = _workRepo.GetById(workId);
            if (work == null)
            {
                return Result<WorkDTO>.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<WorkDTO>.Success(work);
        }

        public Result<IEnumerable<WorkDTO>> GetChildWorks(int parentWorkId, bool activeOnly = true)
        {
            if (parentWorkId <= 0)
                return Result<IEnumerable<WorkDTO>>.Failure("Invalid parent work ID.", "ERR_INVALID_ID");

            if (_workRepo.GetWorkRoutingSnapshot(parentWorkId) == null)
            {
                return Result<IEnumerable<WorkDTO>>.Failure("Parent work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<WorkDTO>>.Success(_workRepo.GetChildWorks(parentWorkId, activeOnly));
        }

        public Result<IEnumerable<(int WorkId, string Title, int DepthLevel)>> GetWorkAncestorsBreadcrumb(int workId)
        {
            if (workId <= 0)
                return Result<IEnumerable<(int WorkId, string Title, int DepthLevel)>>.Failure("Invalid work ID.", "ERR_INVALID_ID");

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<(int WorkId, string Title, int DepthLevel)>>.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<(int WorkId, string Title, int DepthLevel)>>.Success(_workRepo.GetWorkAncestorsBreadcrumb(workId));
        }

        public Result<IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)>> GetFullSubtreeDescendants(int rootWorkId)
        {
            if (rootWorkId <= 0)
                return Result<IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)>>.Failure("Invalid root work ID.", "ERR_INVALID_ID");

            if (_workRepo.GetWorkRoutingSnapshot(rootWorkId) == null)
            {
                return Result<IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)>>.Failure("Root work not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)>>.Success(_workRepo.GetFullSubtreeDescendants(rootWorkId));
        }

        // =========================================================================
        // Catalog Search & Lookups
        // =========================================================================
        public IEnumerable<WorkDTO> SearchWorksCatalog(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null)
        {
            searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            return _workRepo.SearchWorks(searchTerm, contentType, isActive);
        }

        public IEnumerable<(int WorkId, string Title, WorkContentType ContentType)> GetEligibleParentsLookup(int? excludeWorkId = null, string? searchTerm = null)
        {
            int? normalizedExcludeId = excludeWorkId is > 0 ? excludeWorkId : null;
            searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

            return _workRepo.GetEligibleParentsLookup(normalizedExcludeId, searchTerm);
        }

        // =========================================================================
        // Defensive & Exclusive Routing Guards
        // =========================================================================
        public Result<bool> HasActiveChildWorks(int workId)
        {
            if (workId <= 0)
                return Result<bool>.Failure("Invalid work ID.", "ERR_INVALID_ID");

            return Result<bool>.Success(_workRepo.HasActiveChildWorks(workId));
        }

        public Result ValidateWorkRouting(int workId, WorkContentType expectedContentType)
        {
            if (workId <= 0)
                return Result.Failure("Invalid work ID.", "ERR_INVALID_ID");

            if (!Enum.IsDefined(expectedContentType))
                return Result.Failure("The specified content type is invalid.", "ERR_INVALID_CONTENT_TYPE");

            var snapshot = _workRepo.GetWorkRoutingSnapshot(workId);
            if (snapshot == null)
            {
                return Result.Failure("Work not found.", "ERR_WORK_NOT_FOUND");
            }

            if (!snapshot.Value.IsActive)
            {
                return Result.Failure("Work is inactive and cannot be routed to a subtype.", "ERR_WORK_INACTIVE");
            }

            if (snapshot.Value.ContentType != expectedContentType)
            {
                return Result.Failure($"Work content type '{snapshot.Value.ContentType}' does not match expected '{expectedContentType}'.", "ERR_CONTENT_TYPE_MISMATCH");
            }

            return Result.Success();
        }
    }
}

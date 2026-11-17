using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IWorkRepository
    {
        // =========================================================================
        // 1. Create & Update Operations (OP-03)
        // =========================================================================
        int InsertWork(WorkDTO dto);
        bool UpdateWork(WorkDTO dto);
        bool DetachFromParent(int workId);

        // =========================================================================
        // 2. Defensive, Tree Cycle & Exclusive Routing Checks
        // =========================================================================
        bool ExistsAndIsActive(int workId);
        bool CreatesCircularReference(int workId, int targetParentId);
        (WorkContentType ContentType, bool IsActive)? GetWorkRoutingSnapshot(int workId);
        bool IsTitleTakenUnderParent(string title, int? parentWorkId, WorkContentType contentType, int? excludeId = null);

        // =========================================================================
        // 3. Read & Tree Traversal Operations
        // =========================================================================
        WorkDTO? GetById(int workId);
        IEnumerable<WorkDTO> GetChildWorks(int parentWorkId, bool activeOnly = true);
        IEnumerable<(int WorkId, string Title, int DepthLevel)> GetWorkAncestorsBreadcrumb(int workId);
        IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)> GetFullSubtreeDescendants(int rootWorkId);

        // =========================================================================
        // 4. Catalog Search, Lookups & Deactivation Guards
        // =========================================================================
        IEnumerable<WorkDTO> SearchWorks(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null);
        IEnumerable<(int WorkId, string Title, WorkContentType ContentType)> GetEligibleParentsLookup(int? excludeWorkId = null, string? searchTerm = null);
        bool HasActiveChildWorks(int workId);
    }
}

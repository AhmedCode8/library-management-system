using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IWorkRepository
    {
        // Create (OP-03)
        int InsertWork(WorkDTO dto);

        // Update (OP-03)
        bool UpdateWork(WorkDTO dto);

        // Read & Tree Traversal
        WorkDTO? GetById(int workId);
        IEnumerable<WorkDTO> GetChildWorks(int parentWorkId, bool activeOnly = true);
        IEnumerable<WorkDTO> SearchWorks(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null);

        // Defensive, Tree Cycle & Exclusive Routing Checks
        bool ExistsAndIsActive(int workId);
        bool CreatesCircularReference(int workId, int targetParentId);
        (WorkContentType ContentType, bool IsActive)? GetWorkRoutingSnapshot(int workId);
        bool IsTitleTakenUnderParent(string title, int? parentWorkId, WorkContentType contentType, int? excludeId = null);
    }
}

using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IWorkService
    {
        // OP-03: Registers a new intellectual work (root or child) and returns the generated WorkId on success.
        Result<int> CreateWork(WorkDTO dto);

        // OP-03: Updates work metadata and/or parent link while preserving ContentType and guarding against circular references.
        Result UpdateWork(WorkDTO dto);

        // Hierarchy management: detaches a child work from its parent so it becomes a root work.
        Result DetachFromParent(int workId);

        // Read & Tree Traversal
        Result<WorkDTO> GetWorkById(int workId);
        Result<IEnumerable<WorkDTO>> GetChildWorks(int parentWorkId, bool activeOnly = true);
        Result<IEnumerable<(int WorkId, string Title, int DepthLevel)>> GetWorkAncestorsBreadcrumb(int workId);
        Result<IEnumerable<(int WorkId, string Title, int? ParentWorkId, int Level)>> GetFullSubtreeDescendants(int rootWorkId);

        // Catalog Search & Lookups
        IEnumerable<WorkDTO> SearchWorksCatalog(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null);
        IEnumerable<(int WorkId, string Title, WorkContentType ContentType)> GetEligibleParentsLookup(int? excludeWorkId = null, string? searchTerm = null);

        // Defensive & Exclusive Routing Guards
        Result<bool> HasActiveChildWorks(int workId);
        Result ValidateWorkRouting(int workId, WorkContentType expectedContentType);
    }
}

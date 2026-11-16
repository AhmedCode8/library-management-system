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

        // Lifecycle control (Strict No-DELETE Policy): deactivates (archives) or reactivates a work.
        Result ChangeWorkStatus(int workId, bool isActive);

        // Read & Tree Traversal
        Result<WorkDTO> GetWorkById(int workId);
        Result<IEnumerable<WorkDTO>> GetChildWorks(int parentWorkId, bool activeOnly = true);
        IEnumerable<WorkDTO> SearchWorksCatalog(string? searchTerm = null, WorkContentType? contentType = null, bool? isActive = null);

        // Exclusive Routing Guard: validates that the work exists, is active, and matches the expected content type.
        Result ValidateWorkRouting(int workId, WorkContentType expectedContentType);
    }
}

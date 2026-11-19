using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IWorkAuthorRepository
    {
        // =========================================================================
        // 1. Composite Assignment Write Operations (OP-04)
        // =========================================================================
        bool InsertWorkAuthor(WorkAuthorDTO dto);
        bool DeleteWorkAuthor(int workId, int authorId, string role);
        bool UpdateContributorRole(int workId, int authorId, string oldRole, string newRole);

        // =========================================================================
        // 2. Triplet & Referential Integrity Guards
        // =========================================================================
        bool ExistsAssignment(int workId, int authorId, string role);
        bool HasAnyContributors(int workId);
        bool HasLinkedActiveWorks(int authorId);

        // =========================================================================
        // 3. Joined Snapshot Reads & Lookups
        // =========================================================================
        IEnumerable<WorkContributorSnapshotDTO> GetContributorsByWorkId(int workId);
        IEnumerable<AuthorWorkSnapshotDTO> GetWorksByAuthorId(int authorId, bool activeWorksOnly = true);
        IEnumerable<string> GetDistinctRolesLookup();
    }
}

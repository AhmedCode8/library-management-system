using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IWorkAuthorService
    {
        // OP-04: Assigns an active author to an active intellectual work under a specific normalized role.
        Result AssignContributor(WorkAuthorDTO dto);

        // Removes a specific (WorkId, AuthorId, Role) assignment without affecting the underlying work or author.
        Result RemoveContributor(int workId, int authorId, string role);

        // Updates an existing contributor's role in place while guarding against duplicate composite triplets.
        Result UpdateContributorRole(int workId, int authorId, string oldRole, string newRole);

        // Joined Snapshot Reads & Lookups
        Result<IEnumerable<WorkContributorSnapshotDTO>> GetWorkContributors(int workId);
        Result<IEnumerable<AuthorWorkSnapshotDTO>> GetAuthorWorks(int authorId, bool activeWorksOnly = true);
        IEnumerable<string> GetDistinctRolesLookup();

        // Integrity Guard (used by downstream Level-2 operations such as OP-06 & OP-07)
        Result<bool> HasContributors(int workId);
    }
}

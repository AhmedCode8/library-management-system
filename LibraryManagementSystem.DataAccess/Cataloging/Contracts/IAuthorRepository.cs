using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IAuthorRepository
    {
        // =========================================================================
        // 1. Create, Update & Lifecycle Operations (Strict No-DELETE Policy)
        // =========================================================================
        int InsertAuthor(AuthorDTO dto);
        bool UpdateAuthor(AuthorDTO dto);
        bool SetAuthorActiveStatus(int authorId, bool isActive);

        // =========================================================================
        // 2. Defensive & OP-04 Eligibility Checks
        // =========================================================================
        bool ExistsAndIsActive(int authorId);
        bool IsAuthorIdentityTaken(string fullName, string? nationality = null, int? excludeAuthorId = null);

        // =========================================================================
        // 3. Read & Catalog Search Operations
        // =========================================================================
        AuthorDTO? GetById(int authorId);
        IEnumerable<AuthorDTO> SearchAuthors(string? searchTerm = null, string? nationality = null, bool? isActive = null);
    }
}

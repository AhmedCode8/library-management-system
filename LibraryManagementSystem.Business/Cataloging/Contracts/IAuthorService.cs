using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.Cataloging;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IAuthorService
    {
        // Author Registration & Metadata Management
        Result<int> CreateAuthor(AuthorDTO dto);
        Result UpdateAuthor(AuthorDTO dto);

        // Lifecycle Control (Strict No-DELETE Policy)
        Result ChangeAuthorStatus(int authorId, bool isActive);

        // Read & Catalog Search
        Result<AuthorDTO> GetAuthorById(int authorId);
        IEnumerable<AuthorDTO> SearchAuthorsCatalog(string? searchTerm = null, string? nationality = null, bool? isActive = null);
    }
}

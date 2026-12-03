using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.PrintedBooks;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IBookPrintService
    {
        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-07)
        // =========================================================================
        Result<int> CreateBookPrint(BookPrintDTO dto);
        Result UpdateBookPrint(BookPrintDTO dto);
        Result DeleteBookPrint(int bookPrintId);

        // =========================================================================
        // 2. Direct Reads, 3-Way Snapshots & Printed Catalog Search
        // =========================================================================
        Result<BookPrintDTO> GetBookPrintById(int bookPrintId);
        Result<BookPrintDetailsSnapshotDTO> GetBookPrintDetailsById(int bookPrintId);
        Result<BookPrintDTO> GetBookPrintByIsbn(string isbn);
        Result<IEnumerable<BookPrintDTO>> GetEditionsByWorkId(int workId);
        Result<IEnumerable<BookPrintDetailsSnapshotDTO>> GetEditionsByWorkIdWithDetails(int workId);
        Result<IEnumerable<BookPrintDetailsSnapshotDTO>> GetEditionsByPublisherId(
            int publisherId,
            bool activeWorksOnly = true);
        IEnumerable<BookPrintDetailsSnapshotDTO> SearchPrintedBooksCatalog(
            string? searchTerm = null,
            int? publisherId = null,
            string? coverType = null,
            bool? isWorkActive = null);

        // =========================================================================
        // 3. Work-Level & Downstream Provisioning Guards (OP-08 / OP-12)
        // =========================================================================
        Result<int> ValidateEditionForProvisioning(int bookPrintId);
        Result<bool> IsEditionDuplicateWarning(int workId, string? editionName, int? publisherId, int? excludeBookPrintId = null);
        Result<int> GetEditionCountByWorkId(int workId);
        Result<bool> HasPrintEditions(int workId);
    }
}

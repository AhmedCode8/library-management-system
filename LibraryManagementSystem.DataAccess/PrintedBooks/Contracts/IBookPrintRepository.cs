using LibraryManagementSystem.DTOs.PrintedBooks;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IBookPrintRepository
    {
        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-07)
        // =========================================================================
        int InsertBookPrint(BookPrintDTO dto);
        bool UpdateBookPrint(BookPrintDTO dto);
        bool DeleteBookPrint(int bookPrintId);

        // =========================================================================
        // 2. Defensive, Uniqueness & Downstream (OP-08 / Publisher) Guards
        // =========================================================================
        bool IsIsbnTaken(string isbn, int? excludeBookPrintId = null);
        bool ExistsById(int bookPrintId);
        (int WorkId, bool IsWorkActive)? GetProvisioningSnapshot(int bookPrintId);
        bool HasLinkedPhysicalItems(int bookPrintId);
        bool HasLinkedActiveWorksForPublisher(int publisherId);
        bool IsEditionDuplicateForWork(
            int workId,
            string? editionName,
            int? publisherId,
            int? excludeBookPrintId = null);
        bool HasPrintEditionsForWork(int workId);

        // =========================================================================
        // 3. Direct Reads, 3-Way Joined Snapshots & Printed Catalog Search
        // =========================================================================
        BookPrintDTO? GetById(int bookPrintId);
        IEnumerable<BookPrintDTO> GetByWorkId(int workId);
        BookPrintDTO? GetByIsbn(string isbn);
        BookPrintDetailsSnapshotDTO? GetBookPrintDetailsById(int bookPrintId);
        IEnumerable<BookPrintDetailsSnapshotDTO> GetEditionsByWorkIdWithDetails(int workId);
        IEnumerable<BookPrintDetailsSnapshotDTO> GetEditionsByPublisherId(
            int publisherId,
            bool activeWorksOnly = true);
        IEnumerable<BookPrintDetailsSnapshotDTO> SearchPrintedBooksCatalog(
            string? searchTerm = null,
            int? publisherId = null,
            string? coverType = null,
            bool? isWorkActive = null);
        int GetCountByWorkId(int workId);
    }
}

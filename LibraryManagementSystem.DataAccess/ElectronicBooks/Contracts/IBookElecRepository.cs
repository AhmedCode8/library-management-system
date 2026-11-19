using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IBookElecRepository
    {
        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-05)
        // =========================================================================
        int InsertBookElec(BookElecDTO dto);
        (int WorkId, int ElecId) InsertWorkWithBookElecAtomic(WorkDTO workDto, BookElecDTO bookElecDto);
        bool UpdateBookElec(BookElecDTO dto);
        bool DeleteBookElec(int elecId);
        bool UpdateAccessUrl(int elecId, string newAccessUrl);

        // =========================================================================
        // 2. Defensive & Uniqueness Guards
        // =========================================================================
        bool IsIsbnTaken(string isbn, int? excludeElecId = null);
        bool ExistsById(int elecId);
        bool IsFormatOrUrlDuplicateForWork(int workId, string? fileFormat, string? accessUrl, int? excludeElecId = null);
        bool IsAccessUrlTaken(string accessUrl, int? excludeElecId = null);
        bool HasManifestationsForWork(int workId);

        // =========================================================================
        // 3. Direct Reads, Joined Snapshots & Digital Catalog Search
        // =========================================================================
        BookElecDTO? GetById(int elecId);
        IEnumerable<BookElecDTO> GetByWorkId(int workId);
        BookElecDetailsSnapshotDTO? GetBookElecWithWorkById(int elecId);
        BookElecDTO? GetByIsbn(string isbn);
        IEnumerable<BookElecDetailsSnapshotDTO> SearchElectronicBooksCatalog(
            string? searchTerm = null,
            string? fileFormat = null,
            bool? drmProtection = null,
            bool? isWorkActive = null);
        int GetCountByWorkId(int workId);
    }
}

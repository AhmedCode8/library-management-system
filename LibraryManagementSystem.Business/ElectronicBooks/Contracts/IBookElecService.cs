using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs.ElectronicBooks;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IBookElecService
    {
        // =========================================================================
        // 1. Core Manifestation Write Operations (OP-05)
        // =========================================================================

        // OP-05: Creates a new electronic book manifestation for an active BOOK_ELEC intellectual work.
        Result<int> CreateManifestation(BookElecDTO dto);

        // Updates electronic manifestation metadata while preserving immutable parent WorkId and enforcing uniqueness.
        Result UpdateManifestation(BookElecDTO dto);

        // Surgically updates the cloud/access URL of an electronic manifestation without touching other metadata.
        Result UpdateAccessUrl(int elecId, string newAccessUrl);

        // Deletes an erroneously registered electronic manifestation (safe: no physical_item/loan/reservation FKs).
        Result DeleteManifestation(int elecId);

        // =========================================================================
        // 2. Direct Reads, Joined Snapshots & Digital Catalog Search
        // =========================================================================
        Result<BookElecDTO> GetManifestationById(int elecId);
        Result<BookElecDetailsSnapshotDTO> GetManifestationDetailsById(int elecId);
        Result<BookElecDTO> GetManifestationByIsbn(string isbn);
        Result<IEnumerable<BookElecDTO>> GetManifestationsByWorkId(int workId);
        IEnumerable<BookElecDetailsSnapshotDTO> SearchElectronicBooksCatalog(
            string? searchTerm = null,
            string? fileFormat = null,
            bool? drmProtection = null,
            bool? isWorkActive = null);

        // =========================================================================
        // 3. Work-Level Manifestation Queries & Integrity Guards
        // =========================================================================
        Result<int> GetManifestationCountByWorkId(int workId);
        Result<bool> HasManifestations(int workId);
    }
}

using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IPublisherRepository
    {
        // =========================================================================
        // 1. Create, Update & Lifecycle Operations (Strict No-DELETE Policy)
        // =========================================================================
        int InsertPublisher(PublisherDTO dto);
        bool UpdatePublisher(PublisherDTO dto);
        bool SetPublisherActiveStatus(int publisherId, bool isActive);

        // =========================================================================
        // 2. Defensive & OP-07 Eligibility Guards
        // =========================================================================
        bool ExistsAndIsActive(int publisherId);
        bool ExistsById(int publisherId);
        bool IsPublisherIdentityTaken(string publisherName, string? country = null, int? excludePublisherId = null);

        // =========================================================================
        // 3. Direct Reads, Catalog Search & UI Lookups
        // =========================================================================
        PublisherDTO? GetById(int publisherId);
        IEnumerable<PublisherDTO> SearchPublishers(
            string? searchTerm = null,
            string? country = null,
            bool? isActive = null);
        IEnumerable<(int PublisherId, string PublisherName, string? Country)> GetActivePublishersLookup(
            string? searchTerm = null);
    }
}

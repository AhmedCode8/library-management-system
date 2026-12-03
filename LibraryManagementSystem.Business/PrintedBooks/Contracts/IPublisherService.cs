using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IPublisherService
    {
        // Publisher Registration & Metadata Management
        Result<int> CreatePublisher(PublisherDTO dto);
        Result UpdatePublisher(PublisherDTO dto);

        // Lifecycle Control (Strict No-DELETE Policy)
        Result ChangePublisherStatus(int publisherId, bool isActive);

        // Read, Catalog Search & OP-07 UI Lookup
        Result<PublisherDTO> GetPublisherById(int publisherId);
        IEnumerable<PublisherDTO> SearchPublishersCatalog(
            string? searchTerm = null,
            string? country = null,
            bool? isActive = null);
        IEnumerable<(int PublisherId, string PublisherName, string? Country)> GetActivePublishersLookup(
            string? searchTerm = null);
    }
}

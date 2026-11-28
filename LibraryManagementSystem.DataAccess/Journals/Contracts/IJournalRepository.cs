using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IJournalRepository
    {
        // 1. Core Write & Lifecycle
        int InsertJournal(JournalDTO dto);
        bool UpdateJournal(JournalDTO dto);
        bool DeleteJournal(int journalId);

        // 2. Defensive & Integrity Guards
        bool ExistsById(int journalId);
        bool IsIssnTaken(string issn, int? excludeJournalId = null);
        bool IsJournalNameTaken(string journalName, int? excludeJournalId = null);
        bool HasLinkedArticles(int journalId);

        // 3. Direct Reads & Catalog Lookups
        JournalDTO? GetById(int journalId);
        JournalDTO? GetByIssn(string issn);
        IEnumerable<JournalDTO> SearchJournals(string? searchTerm = null);
        IEnumerable<JournalDTO> GetAllJournals();
    }
}

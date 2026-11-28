using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IJournalService
    {
        Result<int> CreateJournal(JournalDTO dto);
        Result UpdateJournal(JournalDTO dto);
        Result DeleteJournal(int journalId);

        Result<JournalDTO> GetJournalById(int journalId);
        Result<JournalDTO> GetJournalByIssn(string issn);
        IEnumerable<JournalDTO> SearchJournals(string? searchTerm = null);
        IEnumerable<JournalDTO> GetAllJournals();
    }
}

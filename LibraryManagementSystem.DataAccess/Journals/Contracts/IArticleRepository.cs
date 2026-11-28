using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Contracts
{
    public interface IArticleRepository
    {
        // 1. Core Manifestation Write Operations (OP-06)
        int InsertArticle(ArticleDTO dto);
        bool UpdateArticle(ArticleDTO dto);
        bool DeleteArticle(int articleId);

        // 2. Defensive & Integrity Guards
        bool ExistsById(int articleId);
        bool IsWorkAlreadyLinkedToJournal(int workId, int journalId, int? excludeArticleId = null);
        bool HasArticlesForWork(int workId);

        // 3. Direct Reads, Joined Snapshots & Academic Catalog Search
        ArticleDTO? GetById(int articleId);
        IEnumerable<ArticleDTO> GetByWorkId(int workId);
        ArticleDetailsSnapshotDTO? GetArticleDetailsById(int articleId);
        IEnumerable<ArticleDetailsSnapshotDTO> GetArticlesByJournalId(int journalId, bool activeWorksOnly = true);
        IEnumerable<ArticleDetailsSnapshotDTO> SearchArticlesCatalog(
            string? searchTerm = null,
            int? journalId = null,
            bool? isWorkActive = null);
        int GetCountByWorkId(int workId);
    }
}

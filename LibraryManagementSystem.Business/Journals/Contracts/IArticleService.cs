using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Contracts
{
    public interface IArticleService
    {
        // OP-06 Core Operations
        Result<int> CreateArticle(ArticleDTO dto);
        Result UpdateArticle(ArticleDTO dto);
        Result DeleteArticle(int articleId);

        // Direct Reads, 3-Way Snapshots & Academic Search
        Result<ArticleDTO> GetArticleById(int articleId);
        Result<ArticleDetailsSnapshotDTO> GetArticleDetailsById(int articleId);
        Result<IEnumerable<ArticleDTO>> GetArticlesByWorkId(int workId);
        Result<IEnumerable<ArticleDetailsSnapshotDTO>> GetArticlesByJournalId(int journalId, bool activeWorksOnly = true);
        IEnumerable<ArticleDetailsSnapshotDTO> SearchArticlesCatalog(
            string? searchTerm = null,
            int? journalId = null,
            bool? isWorkActive = null);

        // Work-Level Guards
        Result<int> GetArticleCountByWorkId(int workId);
        Result<bool> HasArticles(int workId);
    }
}

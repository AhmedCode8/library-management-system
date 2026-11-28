using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.Business.Validators;
using LibraryManagementSystem.DataAccess.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.Business.Services
{
    public class ArticleService : IArticleService
    {
        private readonly IWorkRepository _workRepo;
        private readonly IWorkAuthorRepository _workAuthorRepo;
        private readonly IJournalRepository _journalRepo;
        private readonly IArticleRepository _articleRepo;

        public ArticleService(
            IWorkRepository workRepo,
            IWorkAuthorRepository workAuthorRepo,
            IJournalRepository journalRepo,
            IArticleRepository articleRepo)
        {
            ArgumentNullException.ThrowIfNull(workRepo, nameof(workRepo));
            ArgumentNullException.ThrowIfNull(workAuthorRepo, nameof(workAuthorRepo));
            ArgumentNullException.ThrowIfNull(journalRepo, nameof(journalRepo));
            ArgumentNullException.ThrowIfNull(articleRepo, nameof(articleRepo));

            _workRepo = workRepo;
            _workAuthorRepo = workAuthorRepo;
            _journalRepo = journalRepo;
            _articleRepo = articleRepo;
        }

        // =========================================================================
        // OP-06: Create Academic Article Manifestation (8-Station Defensive Pipeline)
        // =========================================================================
        public Result<int> CreateArticle(ArticleDTO dto)
        {
            // Station 1: Null payload guard
            if (dto == null)
            {
                return Result<int>.Failure("Article payload cannot be null.", "ERR_NULL_DTO");
            }

            // Station 2: In-memory sanitization & DDL/format validation (Zero DB calls)
            ArticleValidator.Sanitize(dto);
            Result validationResult = ArticleValidator.Validate(dto, requireWorkId: true);
            if (validationResult.IsFailure)
            {
                return Result<int>.Failure(validationResult.ErrorMessage, validationResult.ErrorCode);
            }

            // Station 3: Parent work existence, active status, and Exclusive Subtype Routing Guard (ARTICLE only)
            Result routingGuard = ValidateParentWorkForArticle(dto.WorkId);
            if (routingGuard.IsFailure)
            {
                return Result<int>.Failure(routingGuard.ErrorMessage, routingGuard.ErrorCode);
            }

            // Station 4: OP-04 Contributors Hard Gate (work must have at least one assigned contributor)
            if (!_workAuthorRepo.HasAnyContributors(dto.WorkId))
            {
                return Result<int>.Failure(
                    "Cannot publish an article for an intellectual work that has no assigned contributors.",
                    "ERR_WORK_HAS_NO_CONTRIBUTORS");
            }

            // Station 5: Target academic journal existence guard
            if (!_journalRepo.ExistsById(dto.JournalId))
            {
                return Result<int>.Failure("Target academic journal was not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            // Station 6: Duplicate Work-Journal link guard
            if (_articleRepo.IsWorkAlreadyLinkedToJournal(dto.WorkId, dto.JournalId, excludeArticleId: null))
            {
                return Result<int>.Failure(
                    "This intellectual work is already linked to the specified academic journal.",
                    "ERR_DUPLICATE_ARTICLE_JOURNAL_LINK");
            }

            // Station 7 & 8: Persist article manifestation and return generated ID
            int newArticleId = _articleRepo.InsertArticle(dto);

            return newArticleId > 0
                ? Result<int>.Success(newArticleId)
                : Result<int>.Failure("An error occurred while saving the academic article manifestation.", "ERR_DB_INSERT");
        }

        // =========================================================================
        // Update Academic Article Metadata (8-Station Defensive Pipeline)
        // =========================================================================
        public Result UpdateArticle(ArticleDTO dto)
        {
            // Station 1: Null payload & article ID guard
            if (dto == null)
            {
                return Result.Failure("Article payload cannot be null.", "ERR_NULL_DTO");
            }

            if (dto.ArticleId <= 0)
            {
                return Result.Failure("Article ID must be a positive integer.", "ERR_INVALID_ARTICLE_ID");
            }

            // Station 2: In-memory sanitization & validation (WorkId may be omitted as 0 on update)
            ArticleValidator.Sanitize(dto);
            Result validationResult = ArticleValidator.Validate(dto, requireWorkId: false);
            if (validationResult.IsFailure)
            {
                return validationResult;
            }

            // Station 3: Fetch existing article record
            ArticleDTO? existing = _articleRepo.GetById(dto.ArticleId);
            if (existing == null)
            {
                return Result.Failure("Academic article not found.", "ERR_ARTICLE_NOT_FOUND");
            }

            // Station 4: Guard against reassigning the article to a different parent work
            if (dto.WorkId > 0 && dto.WorkId != existing.WorkId)
            {
                return Result.Failure(
                    "Cannot reassign an academic article to a different intellectual work.",
                    "ERR_WORK_REASSIGNMENT_NOT_ALLOWED");
            }

            // Station 5: Verify parent work is still active and of type ARTICLE
            Result routingGuard = ValidateParentWorkForArticle(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            // Station 6: Verify target journal exists
            if (!_journalRepo.ExistsById(dto.JournalId))
            {
                return Result.Failure("Target academic journal was not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            // Station 7: Guard against duplicate Work-Journal link excluding current article
            if (_articleRepo.IsWorkAlreadyLinkedToJournal(existing.WorkId, dto.JournalId, excludeArticleId: dto.ArticleId))
            {
                return Result.Failure(
                    "This intellectual work is already linked to the specified academic journal.",
                    "ERR_DUPLICATE_ARTICLE_JOURNAL_LINK");
            }

            // Station 8: Persist update
            bool isUpdated = _articleRepo.UpdateArticle(dto);

            return isUpdated
                ? Result.Success()
                : Result.Failure("Failed to update the academic article.", "ERR_DB_UPDATE");
        }

        // =========================================================================
        // Delete Erroneous Article Manifestation
        // =========================================================================
        public Result DeleteArticle(int articleId)
        {
            if (articleId <= 0)
            {
                return Result.Failure("Article ID must be a positive integer.", "ERR_INVALID_ARTICLE_ID");
            }

            ArticleDTO? existing = _articleRepo.GetById(articleId);
            if (existing == null)
            {
                return Result.Failure("Academic article not found.", "ERR_ARTICLE_NOT_FOUND");
            }

            Result routingGuard = ValidateParentWorkForArticle(existing.WorkId);
            if (routingGuard.IsFailure)
            {
                return routingGuard;
            }

            bool isDeleted = _articleRepo.DeleteArticle(articleId);

            return isDeleted
                ? Result.Success()
                : Result.Failure("Failed to delete the academic article.", "ERR_DB_DELETE");
        }

        // =========================================================================
        // Direct Reads, 3-Way Snapshots & Academic Catalog Search
        // =========================================================================
        public Result<ArticleDTO> GetArticleById(int articleId)
        {
            if (articleId <= 0)
            {
                return Result<ArticleDTO>.Failure("Article ID must be a positive integer.", "ERR_INVALID_ARTICLE_ID");
            }

            ArticleDTO? article = _articleRepo.GetById(articleId);
            if (article == null)
            {
                return Result<ArticleDTO>.Failure("Academic article not found.", "ERR_ARTICLE_NOT_FOUND");
            }

            return Result<ArticleDTO>.Success(article);
        }

        public Result<ArticleDetailsSnapshotDTO> GetArticleDetailsById(int articleId)
        {
            if (articleId <= 0)
            {
                return Result<ArticleDetailsSnapshotDTO>.Failure("Article ID must be a positive integer.", "ERR_INVALID_ARTICLE_ID");
            }

            ArticleDetailsSnapshotDTO? details = _articleRepo.GetArticleDetailsById(articleId);
            if (details == null)
            {
                return Result<ArticleDetailsSnapshotDTO>.Failure("Academic article not found.", "ERR_ARTICLE_NOT_FOUND");
            }

            return Result<ArticleDetailsSnapshotDTO>.Success(details);
        }

        public Result<IEnumerable<ArticleDTO>> GetArticlesByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<IEnumerable<ArticleDTO>>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            if (_workRepo.GetWorkRoutingSnapshot(workId) == null)
            {
                return Result<IEnumerable<ArticleDTO>>.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            return Result<IEnumerable<ArticleDTO>>.Success(_articleRepo.GetByWorkId(workId));
        }

        public Result<IEnumerable<ArticleDetailsSnapshotDTO>> GetArticlesByJournalId(int journalId, bool activeWorksOnly = true)
        {
            if (journalId <= 0)
            {
                return Result<IEnumerable<ArticleDetailsSnapshotDTO>>.Failure("Journal ID must be a positive integer.", "ERR_INVALID_JOURNAL_ID");
            }

            if (!_journalRepo.ExistsById(journalId))
            {
                return Result<IEnumerable<ArticleDetailsSnapshotDTO>>.Failure("Target academic journal was not found.", "ERR_JOURNAL_NOT_FOUND");
            }

            return Result<IEnumerable<ArticleDetailsSnapshotDTO>>.Success(_articleRepo.GetArticlesByJournalId(journalId, activeWorksOnly));
        }

        public IEnumerable<ArticleDetailsSnapshotDTO> SearchArticlesCatalog(
            string? searchTerm = null,
            int? journalId = null,
            bool? isWorkActive = null)
        {
            if (journalId.HasValue && journalId.Value <= 0)
            {
                return Enumerable.Empty<ArticleDetailsSnapshotDTO>();
            }

            string? sanitizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
            return _articleRepo.SearchArticlesCatalog(sanitizedTerm, journalId, isWorkActive);
        }

        // =========================================================================
        // Work-Level Guards
        // =========================================================================
        public Result<int> GetArticleCountByWorkId(int workId)
        {
            if (workId <= 0)
            {
                return Result<int>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<int>.Success(_articleRepo.GetCountByWorkId(workId));
        }

        public Result<bool> HasArticles(int workId)
        {
            if (workId <= 0)
            {
                return Result<bool>.Failure("Work ID must be a positive integer.", "ERR_INVALID_WORK_ID");
            }

            return Result<bool>.Success(_articleRepo.HasArticlesForWork(workId));
        }

        // =========================================================================
        // Internal Exclusive Subtype Routing Guard Helper
        // =========================================================================
        private Result ValidateParentWorkForArticle(int workId)
        {
            var snapshot = _workRepo.GetWorkRoutingSnapshot(workId);
            if (snapshot == null)
            {
                return Result.Failure("Target intellectual work was not found.", "ERR_WORK_NOT_FOUND");
            }

            if (!snapshot.Value.IsActive)
            {
                return Result.Failure("Target intellectual work is inactive.", "ERR_WORK_INACTIVE");
            }

            if (snapshot.Value.ContentType != WorkContentType.Article)
            {
                return Result.Failure(
                    "Cannot publish an academic article for a work whose content type is not ARTICLE.",
                    "ERR_CONTENT_TYPE_MISMATCH");
            }

            return Result.Success();
        }
    }
}
